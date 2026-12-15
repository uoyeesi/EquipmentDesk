using EquipmentDesk.Core;

namespace EquipmentDesk.Web.Models;

public class DashboardViewModel
{
    public required DateOnly Today { get; init; }
    public required int Total { get; init; }
    public required int Available { get; init; }
    public required int OnLoan { get; init; }
    public required int Overdue { get; init; }
    public required int InRepair { get; init; }
    public required IReadOnlyList<Item> DueNext { get; init; }
}

public class EquipmentListViewModel
{
    public required DateOnly Today { get; init; }

    /// <summary>The filter in use, or an empty string for all items.</summary>
    public required string Status { get; init; }
    public required int Total { get; init; }
    public required IReadOnlyList<Item> Items { get; init; }
}

public class DetailsViewModel
{
    public required DateOnly Today { get; init; }
    public required Item Item { get; init; }

    /// <summary>The check-out form: empty at first, or what was typed when it had a problem.</summary>
    public required LoanForm Loan { get; init; }
}