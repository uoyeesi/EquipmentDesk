namespace EquipmentDesk.Core;

public enum ItemStatus { Available, OnLoan, InRepair }

/// <summary>
/// A piece of equipment, and the rules about what can happen to it. Each
/// change checks its own precondition, so an item cannot be put into a state
/// that makes no sense, whatever a controller asks of it.
/// </summary>
public class Item
{
    // Used when an item is read back from the database.
    private Item()
    {
        Name = "";
        Category = "";
        Location = "";
        Notes = "";
        Shape = Catalog.DefaultShape;

    }

    public Item(string name, string category, string location, string notes = "", string shape = Catalog.DefaultShape)
    {
        Name = name.Trim();
        Category = category;
        Location = location.Trim();
        Notes = notes.Trim();
        Shape = Catalog.IsShape(shape) ? shape : Catalog.DefaultShape;
        Status = ItemStatus.Available;
    }

    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Category { get; private set; }
    public string Location { get; private set; }
    public string Notes { get; private set; }
    public string Shape { get; private set; }
    public ItemStatus Status { get; private set; }

    /// <summary>Every loan this item has had, oldest first.</summary>
    public List<Loan> Loans { get; private set; } = [];

    /// <summary>The loan that is still out, if there is one.</summary>
    public Loan? CurrentLoan => Loans.FirstOrDefault(loan => loan.IsOpen);

    /// <summary>Overdue is never stored. It is worked out from the due date each time.</summary>
    public bool IsOverdue(DateOnly today)
    {
        return Status == ItemStatus.OnLoan && CurrentLoan is { } loan && loan.DueBack < today;
    }

    public void Update(string name, string category, string location, string notes, string? shape = null)
    {
        Name = name.Trim();
        Category = category;
        Location = location.Trim();
        Notes = notes.Trim();
        if (shape is not null)
        {
            Shape = Catalog.IsShape(shape) ? shape : Catalog.DefaultShape;
        }
    }

    /// <summary>Lends the item out. Returns false, and changes nothing, if that is not allowed.</summary>
    public bool CheckOut(string team, DateOnly dueBack, DateOnly today)
    {
        if (Status != ItemStatus.Available || dueBack < today || string.IsNullOrWhiteSpace(team))
        {
            return false;
        }

        Loans.Add(new Loan(team.Trim(), today, dueBack));
        Status = ItemStatus.OnLoan;
        return true;
    }

    /// <summary>Takes the item back. The loan stays in the history, now closed.</summary>
    public bool Return(DateOnly today)
    {
        if (Status != ItemStatus.OnLoan)
        {
            return false;
        }

        CurrentLoan?.Close(today);
        Status = ItemStatus.Available;
        return true;
    }

    public bool SendForRepair()
    {
        if (Status != ItemStatus.Available)
        {
            return false;
        }

        Status = ItemStatus.InRepair;
        return true;
    }

    public bool MarkRepaired()
    {
        if (Status != ItemStatus.InRepair)
        {
            return false;
        }

        Status = ItemStatus.Available;
        return true;
    }
}