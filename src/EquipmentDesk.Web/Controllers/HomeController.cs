using System.Diagnostics;
using EquipmentDesk.Core;
using EquipmentDesk.Web.Data;
using EquipmentDesk.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentDesk.Web.Controllers;

// Every page here needs someone signed in. Program.cs sets that for all
// controllers at once, so no page can be left open by forgetting an attribute.
public class HomeController : Controller
{
    private readonly EquipmentStore _store;

    public HomeController(EquipmentStore store)
    {
        _store = store;
    }

    // The dashboard: a count per status, and what is due back next.
    public async Task<IActionResult> Index()
    {
        var today = _store.Today;
        var items = await _store.AllAsync();

        var model = new DashboardViewModel
        {
            Today = today,
            Total = items.Count,
            Available = items.Count(i => i.Status == ItemStatus.Available),
            OnLoan = items.Count(i => i.Status == ItemStatus.OnLoan),
            Overdue = items.Count(i => i.IsOverdue(today)),
            InRepair = items.Count(i => i.Status == ItemStatus.InRepair),
            DueNext = items
                .Where(i => i.CurrentLoan is not null)
                .OrderBy(i => i.CurrentLoan!.DueBack)
                .ThenBy(i => i.Name)
                .Take(5)
                .ToList(),
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset()
    {
        await _store.ResetAsync();
        TempData["Notice"] = "The demo data is back to how it started.";
        return RedirectToAction(nameof(Index));
    }

    // Shown in place of a bare error, for example when an address does not
    // exist. Program.cs sends those requests here with the status code.
    // Open to everyone, so a mistyped address is explained even before signing in.
    [AllowAnonymous]
    public IActionResult StatusPage(int id)
    {
        return View(id);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}