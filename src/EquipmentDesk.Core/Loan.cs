namespace EquipmentDesk.Core;

/// <summary>One time an item was lent out. BackOn is empty while it is still out.</summary>
public class Loan
{
    // Used when a loan is read back from the database.
    private Loan()
    {
        Team = "";
    }

    internal Loan(string team, DateOnly outOn, DateOnly dueBack)
    {
        Team = team;
        OutOn = outOn;
        DueBack = dueBack;
    }

    public int Id { get; private set; }
    public int ItemId { get; private set; }
    public string Team { get; private set; }
    public DateOnly OutOn { get; private set; }
    public DateOnly DueBack { get; private set; }
    public DateOnly? BackOn { get; private set; }

    public bool IsOpen => BackOn is null;

    internal void Close(DateOnly today)
    {
        BackOn = today;
    }
}