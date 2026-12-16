namespace EquipmentDesk.Core;

/// <summary>What the equipment list has been asked to show.</summary>
public record ListQuery(string Status = "", string Search = "", string Sort = "name", bool Descending = false);

/// <summary>
/// Filters, searches and sorts the equipment list. It works on items that are
/// already loaded, which suits a list this size and keeps the logic easy to test.
/// </summary>
public static class ItemList
{
    public static readonly IReadOnlyList<string> Statuses = ["Available", "OnLoan", "Overdue", "InRepair"];
    public static readonly IReadOnlyList<string> Sorts = ["name", "category", "location", "status", "due"];
    public const int SearchMax = 60;

    /// <summary>
    /// Tidies what arrived in the address. Anyone can type anything there, so
    /// values that are not on the lists fall back to the defaults.
    /// </summary>
    public static ListQuery Clean(string? status, string? search, string? sort, string? direction)
    {
        var text = (search ?? "").Trim();
        if (text.Length > SearchMax)
        {
            text = text[..SearchMax];
        }

        return new ListQuery(
            status is not null && Statuses.Contains(status) ? status : "",
            text,
            sort is not null && Sorts.Contains(sort) ? sort : "name",
            direction == "desc");
    }

    /// <summary>The items to show, in order. The list passed in is not changed.</summary>
    public static List<Item> Apply(IEnumerable<Item> items, ListQuery query, DateOnly today)
    {
        // An overdue item is still on loan, so "On loan" includes it.
        var shown = query.Status switch
        {
            "Available" => items.Where(i => i.Status == ItemStatus.Available),
            "OnLoan" => items.Where(i => i.Status == ItemStatus.OnLoan),
            "Overdue" => items.Where(i => i.IsOverdue(today)),
            "InRepair" => items.Where(i => i.Status == ItemStatus.InRepair),
            _ => items,
        };

        if (query.Search != "")
        {
            shown = shown.Where(i => Matches(i, query.Search));
        }

        var words = StringComparer.OrdinalIgnoreCase;
        var ordered = query.Sort switch
        {
            "category" => Order(shown, i => i.Category, query.Descending, words),
            "location" => Order(shown, i => i.Location, query.Descending, words),
            "status" => Order(shown, i => Urgency(i, today), query.Descending),
            "due" => OrderByDue(shown, query.Descending),
            _ => Order(shown, i => i.Name, query.Descending, words),
        };

        // Ties are settled by name, so the order never jumps about.
        return ordered.ThenBy(i => i.Name, words).ToList();
    }

    // Looks in the name, the category, the place, the notes and the borrower.
    private static bool Matches(Item item, string search)
    {
        bool Has(string? text) => text is not null && text.Contains(search, StringComparison.OrdinalIgnoreCase);

        return Has(item.Name) || Has(item.Category) || Has(item.Location) || Has(item.Notes) || Has(item.CurrentLoan?.Team);
    }

    // Most pressing first: overdue, then on loan, then in repair, then available.
    private static int Urgency(Item item, DateOnly today)
    {
        return item.Status switch
        {
            ItemStatus.OnLoan => item.IsOverdue(today) ? 0 : 1,
            ItemStatus.InRepair => 2,
            _ => 3,
        };
    }

    private static IOrderedEnumerable<Item> Order<TKey>(IEnumerable<Item> items, Func<Item, TKey> key, bool descending, IComparer<TKey>? comparer = null)
    {
        return descending ? items.OrderByDescending(key, comparer) : items.OrderBy(key, comparer);
    }

    // Items that are not on loan have no due date. They go last whichever way the dates run.
    private static IOrderedEnumerable<Item> OrderByDue(IEnumerable<Item> items, bool descending)
    {
        var onLoanFirst = items.OrderBy(i => i.CurrentLoan is null);
        return descending
            ? onLoanFirst.ThenByDescending(i => i.CurrentLoan?.DueBack)
            : onLoanFirst.ThenBy(i => i.CurrentLoan?.DueBack);
    }
}