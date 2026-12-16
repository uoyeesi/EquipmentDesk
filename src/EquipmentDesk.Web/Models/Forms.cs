namespace EquipmentDesk.Web.Models;

/// <summary>What the add and edit form sends back.</summary>
public class ItemFormViewModel
{
    /// <summary>Empty when adding a new item.</summary>
    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? Category { get; set; }
    public string? Location { get; set; }
    public string? Notes { get; set; }
    public string? Shape { get; set; }
    public bool IsNew => Id is null;
}

/// <summary>What the check-out form sends back.</summary>
public class LoanForm
{
    public string? Team { get; set; }
    public DateOnly? DueBack { get; set; }
}