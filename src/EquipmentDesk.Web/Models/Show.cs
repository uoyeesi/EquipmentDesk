using System.Globalization;
using EquipmentDesk.Core;

namespace EquipmentDesk.Web.Models;

/// <summary>How things are worded on a page: statuses, dates, and how far off a due date is.</summary>
public static class Show
{
    public static string Status(Item item, DateOnly today) => item.Status switch
    {
        ItemStatus.OnLoan => item.IsOverdue(today) ? "Overdue" : "On loan",
        ItemStatus.InRepair => "In repair",
        _ => "Available",
    };

    // The same four states as short words, for the stylesheet.
    public static string StatusKey(Item item, DateOnly today) => item.Status switch
    {
        ItemStatus.OnLoan => item.IsOverdue(today) ? "overdue" : "onloan",
        ItemStatus.InRepair => "inrepair",
        _ => "available",
    };

    public static string Date(DateOnly date) => date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    public static string Due(DateOnly dueBack, DateOnly today)
    {
        var days = dueBack.DayNumber - today.DayNumber;
        return days switch
        {
            0 => "due today",
            1 => "due tomorrow",
            > 1 => $"due in {days} days",
            -1 => "1 day overdue",
            _ => $"{-days} days overdue",
        };
    }
}