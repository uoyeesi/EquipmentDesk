using EquipmentDesk.Core;
using Xunit;

namespace EquipmentDesk.Tests;

public class ItemTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    private static Item NewItem() => new("Projector", "Audio and video", "Storage room B");

    private static Item ItemOnLoan(int dueInDays = 7)
    {
        var item = NewItem();
        item.CheckOut("Training team", Today.AddDays(dueInDays), Today);
        return item;
    }

    [Fact]
    public void A_new_item_is_available_and_has_no_loans()
    {
        var item = NewItem();

        Assert.Equal(ItemStatus.Available, item.Status);
        Assert.Empty(item.Loans);
        Assert.Null(item.CurrentLoan);
    }

    [Fact]
    public void An_available_item_can_be_checked_out()
    {
        var item = NewItem();

        var done = item.CheckOut("Training team", Today.AddDays(7), Today);

        Assert.True(done);
        Assert.Equal(ItemStatus.OnLoan, item.Status);
        var loan = Assert.Single(item.Loans);
        Assert.Equal("Training team", loan.Team);
        Assert.Equal(Today, loan.OutOn);
        Assert.Equal(Today.AddDays(7), loan.DueBack);
        Assert.True(loan.IsOpen);
    }

    [Fact]
    public void An_item_on_loan_cannot_be_checked_out_again()
    {
        var item = ItemOnLoan();

        var done = item.CheckOut("Finance team", Today.AddDays(3), Today);

        Assert.False(done);
        Assert.Equal("Training team", Assert.Single(item.Loans).Team);
    }

    [Fact]
    public void A_due_date_in_the_past_is_refused()
    {
        var item = NewItem();

        Assert.False(item.CheckOut("Training team", Today.AddDays(-1), Today));
        Assert.Equal(ItemStatus.Available, item.Status);
        Assert.Empty(item.Loans);
    }

    [Fact]
    public void A_loan_can_be_due_back_the_same_day()
    {
        Assert.True(NewItem().CheckOut("Training team", Today, Today));
    }

    [Fact]
    public void Returning_an_item_closes_the_loan_and_keeps_it_in_the_history()
    {
        var item = ItemOnLoan();

        var done = item.Return(Today.AddDays(2));

        Assert.True(done);
        Assert.Equal(ItemStatus.Available, item.Status);
        Assert.Null(item.CurrentLoan);
        Assert.Equal(Today.AddDays(2), Assert.Single(item.Loans).BackOn);
    }

    [Fact]
    public void An_item_that_is_not_on_loan_cannot_be_returned()
    {
        Assert.False(NewItem().Return(Today));
    }

    [Fact]
    public void An_item_is_overdue_only_after_its_due_date()
    {
        var item = ItemOnLoan(dueInDays: 2);

        Assert.False(item.IsOverdue(Today.AddDays(2)));
        Assert.True(item.IsOverdue(Today.AddDays(3)));
    }

    [Fact]
    public void Overdue_is_worked_out_not_stored()
    {
        var item = ItemOnLoan(dueInDays: 2);

        Assert.True(item.IsOverdue(Today.AddDays(10)));
        Assert.Equal(ItemStatus.OnLoan, item.Status);
    }

    [Fact]
    public void A_returned_item_is_never_overdue()
    {
        var item = ItemOnLoan(dueInDays: 2);
        item.Return(Today.AddDays(5));

        Assert.False(item.IsOverdue(Today.AddDays(10)));
    }

    [Fact]
    public void An_available_item_can_go_for_repair_and_come_back()
    {
        var item = NewItem();

        Assert.True(item.SendForRepair());
        Assert.Equal(ItemStatus.InRepair, item.Status);
        Assert.True(item.MarkRepaired());
        Assert.Equal(ItemStatus.Available, item.Status);
    }

    [Fact]
    public void An_item_on_loan_cannot_go_for_repair()
    {
        var item = ItemOnLoan();

        Assert.False(item.SendForRepair());
        Assert.Equal(ItemStatus.OnLoan, item.Status);
    }

    [Fact]
    public void An_item_in_repair_cannot_be_checked_out()
    {
        var item = NewItem();
        item.SendForRepair();

        Assert.False(item.CheckOut("Training team", Today.AddDays(7), Today));
    }

    [Fact]
    public void Only_an_item_in_repair_can_be_marked_repaired()
    {
        Assert.False(NewItem().MarkRepaired());
    }

    [Fact]
    public void The_history_keeps_every_loan()
    {
        var item = ItemOnLoan();
        item.Return(Today.AddDays(1));
        item.CheckOut("Finance team", Today.AddDays(9), Today.AddDays(2));

        Assert.Equal(2, item.Loans.Count);
        Assert.Equal("Finance team", item.CurrentLoan?.Team);
    }

    [Fact]
    public void Names_and_locations_are_trimmed()
    {
        var item = new Item("  Projector ", "Audio and video", " Storage room B  ");

        Assert.Equal("Projector", item.Name);
        Assert.Equal("Storage room B", item.Location);

        item.Update(" Big projector ", "Audio and video", " Front desk ", " Needs a new lamp. ");

        Assert.Equal("Big projector", item.Name);
        Assert.Equal("Front desk", item.Location);
        Assert.Equal("Needs a new lamp.", item.Notes);
    }
}