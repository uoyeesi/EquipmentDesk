using EquipmentDesk.Core;
using Xunit;

namespace EquipmentDesk.Tests;

public class DemoDataTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void The_demo_starts_with_something_in_every_state()
    {
        var items = DemoData.Create(Today);

        Assert.Equal(12, items.Count);
        Assert.Equal(5, items.Count(i => i.Status == ItemStatus.Available));
        Assert.Equal(5, items.Count(i => i.Status == ItemStatus.OnLoan));
        Assert.Equal(2, items.Count(i => i.Status == ItemStatus.InRepair));
        Assert.Equal(2, items.Count(i => i.IsOverdue(Today)));
    }

    [Fact]
    public void Every_demo_item_passes_the_form_rules()
    {
        foreach (var item in DemoData.Create(Today))
        {
            Assert.Empty(ItemRules.Check(item.Name, item.Category, item.Location, item.Notes));
        }
    }

    [Fact]
    public void Every_demo_loan_names_a_team_from_the_list()
    {
        var teams = DemoData.Create(Today).SelectMany(i => i.Loans).Select(l => l.Team);

        Assert.All(teams, team => Assert.Contains(team, Catalog.Teams));
    }
}