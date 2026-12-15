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

        return View(new DetailsViewModel { Today = _store.Today, Item = item });
    }
}