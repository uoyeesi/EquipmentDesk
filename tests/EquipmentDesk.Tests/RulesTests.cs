using EquipmentDesk.Core;
using Xunit;

namespace EquipmentDesk.Tests;

public class RulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void A_complete_item_has_no_problems()
    {
        Assert.Empty(ItemRules.Check("Projector", "Audio and video", "Storage room B", "Lamp replaced in May."));
    }

    [Fact]
    public void A_blank_name_and_location_are_reported()
    {
        var errors = ItemRules.Check("   ", "Office", null, null);

        Assert.Equal("Enter a name.", errors["Name"]);
        Assert.Equal("Enter where it is kept.", errors["Location"]);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void A_category_must_come_from_the_list()
    {
        Assert.True(ItemRules.Check("Projector", "Snacks", "Storage room B", null).ContainsKey("Category"));
        Assert.True(ItemRules.Check("Projector", null, "Storage room B", null).ContainsKey("Category"));
    }

    [Fact]
    public void Text_that_is_too_long_is_reported()
    {
        var errors = ItemRules.Check(new string('a', 61), "Office", new string('b', 61), new string('c', 201));

        Assert.Equal(new[] { "Location", "Name", "Notes" }, errors.Keys.OrderBy(key => key).ToArray());
    }

    [Fact]
    public void Text_at_the_limit_is_fine()
    {
        Assert.Empty(ItemRules.Check(new string('a', 60), "Office", new string('b', 60), new string('c', 200)));
    }

    [Fact]
    public void A_loan_needs_a_team_from_the_list_and_a_date()
    {
        var errors = LoanRules.Check("Nobody in particular", null, Today);

        Assert.Equal("Choose who is borrowing it.", errors["Team"]);
        Assert.Equal("Enter the date it is due back.", errors["DueBack"]);
    }

    [Fact]
    public void A_due_date_in_the_past_is_reported()
    {
        var errors = LoanRules.Check("Finance team", Today.AddDays(-1), Today);

        Assert.Equal("The due date cannot be in the past.", Assert.Single(errors).Value);
    }

    [Fact]
    public void A_loan_due_today_is_fine()
    {
        Assert.Empty(LoanRules.Check("Finance team", Today, Today));
    }
}