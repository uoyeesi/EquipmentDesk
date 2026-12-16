using EquipmentDesk.Core;
using EquipmentDesk.Web.Data;
using EquipmentDesk.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentDesk.Web.Controllers;

public class EquipmentController : Controller
{
    private readonly EquipmentStore _store;

    public EquipmentController(EquipmentStore store)
    {
        _store = store;
    }

    // /Equipment, or /Equipment?status=Overdue
    public async Task<IActionResult> Index(string? status)
    {
        var today = _store.Today;
        var all = await _store.AllAsync();

        // An overdue item is still on loan, so "On loan" includes it.
        IEnumerable<Item> shown = status switch
        {
            "Available" => all.Where(i => i.Status == ItemStatus.Available),
            "OnLoan" => all.Where(i => i.Status == ItemStatus.OnLoan),
            "Overdue" => all.Where(i => i.IsOverdue(today)),
            "InRepair" => all.Where(i => i.Status == ItemStatus.InRepair),
            _ => all,
        };

        var model = new EquipmentListViewModel
        {
            Today = today,
            Status = status is "Available" or "OnLoan" or "Overdue" or "InRepair" ? status : "",
            Total = all.Count,
            Items = shown.ToList(),
        };
        return View(model);
    }

    // /Equipment/Details/3
    public async Task<IActionResult> Details(int id)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var today = _store.Today;
        return View(new DetailsViewModel
        {
            Today = today,
            Item = item,
            Loan = new LoanForm { DueBack = today.AddDays(7) },
        });
    }

    // The empty form.
    public IActionResult Create()
    {
        return View("Form", new ItemFormViewModel { Shape = Catalog.DefaultShape });
    }

    // The filled-in form. On a problem it is shown again and nothing is saved.
    // On success it redirects, so refreshing the page never adds the item twice.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ItemFormViewModel form)
    {
        form.Id = null;
        if (!Check(form))
        {
            return View("Form", form);
        }

        var item = new Item(form.Name!, form.Category!, form.Location!, form.Notes ?? "", form.Shape ?? Catalog.DefaultShape);
        await _store.AddAsync(item);

        TempData["Notice"] = $"“{item.Name}” was added.";
        return RedirectToAction(nameof(Details), new { id = item.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        return View("Form", new ItemFormViewModel
        {
            Id = item.Id,
            Name = item.Name,
            Category = item.Category,
            Location = item.Location,
            Notes = item.Notes,
            Shape = item.Shape,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ItemFormViewModel form)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        form.Id = id;
        if (!Check(form))
        {
            return View("Form", form);
        }

        item.Update(form.Name!, form.Category!, form.Location!, form.Notes ?? "", form.Shape);
        await _store.SaveAsync();

        TempData["Notice"] = "Your changes were saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int id, LoanForm loan)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var today = _store.Today;
        if (item.Status != ItemStatus.Available)
        {
            TempData["Notice"] = "That item is not available to check out.";
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var (field, message) in LoanRules.Check(loan.Team, loan.DueBack, today))
        {
            ModelState.AddModelError("Loan." + field, message);
        }

        if (!ModelState.IsValid)
        {
            return View("Details", new DetailsViewModel { Today = today, Item = item, Loan = loan });
        }

        item.CheckOut(loan.Team!, loan.DueBack!.Value, today);
        await _store.SaveAsync();

        TempData["Notice"] = $"Checked out to the {loan.Team}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var done = item.Return(_store.Today);
        if (done)
        {
            await _store.SaveAsync();
        }

        TempData["Notice"] = done ? "Marked as returned." : "That item was not on loan.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendForRepair(int id)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var done = item.SendForRepair();
        if (done)
        {
            await _store.SaveAsync();
        }

        TempData["Notice"] = done ? "Sent for repair." : "Only an available item can be sent for repair.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Repaired(int id)
    {
        var item = await _store.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        var done = item.MarkRepaired();
        if (done)
        {
            await _store.SaveAsync();
        }

        TempData["Notice"] = done ? "Back in service." : "That item was not in repair.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Runs the rules from the core library and hands any problems to ModelState,
    // which is where the form looks for them.
    private bool Check(ItemFormViewModel form)
    {
        foreach (var (field, message) in ItemRules.Check(form.Name, form.Category, form.Location, form.Notes, form.Shape))
        {
            ModelState.AddModelError(field, message);
        }

        return ModelState.IsValid;
    }
}