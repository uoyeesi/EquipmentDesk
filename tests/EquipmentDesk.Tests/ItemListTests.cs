using EquipmentDesk.Core;
using Xunit;

namespace EquipmentDesk.Tests;

public class ItemListTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    private static List<string> Names(ListQuery query)
    {
        return ItemList.Apply(DemoData.Create(Today), query, Today).Select(i => i.Name).ToList();
    }

    [Fact]
    public void With_nothing_asked_for_everything_is_listed_by_name()
    {
        var names = Names(new ListQuery());

        Assert.Equal(12, names.Count);
        Assert.Equal("Conference speakerphone", names[0]);
        Assert.Equal("Webcam kit", names[11]);
        Assert.Equal(names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList(), names);
    }

    [Fact]
    public void On_loan_includes_the_overdue_items()
    {
        Assert.Equal(5, Names(new ListQuery(Status: "OnLoan")).Count);
        Assert.Equal(new[] { "Extension cord reel", "Loaner laptop, 14 inch" }, Names(new ListQuery(Status: "Overdue")).ToArray());
    }

    [Fact]
    public void Search_looks_at_names_places_and_borrowers_whatever_the_case()
    {
        Assert.Equal(new[] { "Loaner laptop, 14 inch", "Loaner laptop, 15 inch" }, Names(new ListQuery(Search: "LAPTOP")).ToArray());
        Assert.Equal(new[] { "Document scanner", "Label printer" }, Names(new ListQuery(Search: "mail room")).ToArray());
        Assert.Equal(new[] { "Loaner laptop, 14 inch" }, Names(new ListQuery(Search: "finance")).ToArray());
    }

    [Fact]
    public void Search_and_a_status_filter_work_together()
    {
        Assert.Equal(new[] { "Loaner laptop, 15 inch" }, Names(new ListQuery(Status: "Available", Search: "laptop")).ToArray());
    }

    [Fact]
    public void A_search_that_matches_nothing_gives_an_empty_list()
    {
        Assert.Empty(Names(new ListQuery(Search: "submarine")));
    }

    [Fact]
    public void Sorting_by_due_date_puts_the_soonest_first_and_items_not_on_loan_last()
    {
        var names = Names(new ListQuery(Sort: "due"));

        Assert.Equal(
            new[] { "Loaner laptop, 14 inch", "Extension cord reel", "Hand truck", "Projector", "Webcam kit" },
            names.Take(5).ToArray());
        Assert.Equal(12, names.Count);
    }

    [Fact]
    public void Reversing_the_due_dates_still_leaves_items_not_on_loan_last()
    {
        var names = Names(new ListQuery(Sort: "due", Descending: true));

        Assert.Equal(
            new[] { "Webcam kit", "Projector", "Hand truck", "Extension cord reel", "Loaner laptop, 14 inch" },
            names.Take(5).ToArray());
    }

    [Fact]
    public void Sorting_by_status_puts_what_needs_attention_first()
    {
        var names = Names(new ListQuery(Sort: "status"));

        Assert.Equal(
            new[]
            {
                "Extension cord reel", "Loaner laptop, 14 inch",            // overdue
                "Hand truck", "Projector", "Webcam kit",                    // on loan
                "Label printer", "Sign-in tablet",                          // in repair
                "Conference speakerphone", "Document scanner", "Loaner laptop, 15 inch", "Portable whiteboard", "Step ladder",
            },
            names.ToArray());
    }

    [Fact]
    public void A_sort_can_be_reversed()
    {
        var names = Names(new ListQuery(Sort: "name", Descending: true));

        Assert.Equal("Webcam kit", names[0]);
        Assert.Equal("Conference speakerphone", names[11]);
    }

    [Fact]
    public void Anything_unexpected_in_the_address_falls_back_to_the_defaults()
    {
        Assert.Equal(new ListQuery(), ItemList.Clean(null, null, null, null));
        Assert.Equal(new ListQuery(), ItemList.Clean("Stolen", "   ", "price", "sideways"));
        Assert.Equal(
            new ListQuery("Overdue", "laptop", "due", true),
            ItemList.Clean("Overdue", "  laptop ", "due", "desc"));
    }

    [Fact]
    public void A_very_long_search_is_cut_short()
    {
        var query = ItemList.Clean(null, new string('x', 500), null, null);

        Assert.Equal(ItemList.SearchMax, query.Search.Length);
    }

    [Fact]
    public void The_list_it_was_given_is_left_as_it_was()
    {
        var items = DemoData.Create(Today);
        var before = items.ToList();

        ItemList.Apply(items, new ListQuery(Sort: "due", Descending: true), Today);

        Assert.Equal(before, items);
    }
}