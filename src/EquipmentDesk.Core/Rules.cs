namespace EquipmentDesk.Core;

/// <summary>
/// Checks what someone typed into the equipment form. Returns one message per
/// field that has a problem; an empty result means the input is fine.
/// </summary>
public static class ItemRules
{
    public const int NameMax = 60;
    public const int LocationMax = 60;
    public const int NotesMax = 200;

    public static Dictionary<string, string> Check(string? name, string? category, string? location, string? notes, string? shape = null)
    {
        var errors = new Dictionary<string, string>();
        name = (name ?? "").Trim();
        location = (location ?? "").Trim();
        notes = (notes ?? "").Trim();

        if (name.Length == 0)
        {
            errors["Name"] = "Enter a name.";
        }
        else if (name.Length > NameMax)
        {
            errors["Name"] = "Keep the name to 60 characters or fewer.";
        }

        if (category is null || !Catalog.Categories.Contains(category))
        {
            errors["Category"] = "Choose a category.";
        }

        if (location.Length == 0)
        {
            errors["Location"] = "Enter where it is kept.";
        }
        else if (location.Length > LocationMax)
        {
            errors["Location"] = "Keep the location to 60 characters or fewer.";
        }

        if (notes.Length > NotesMax)
        {
            errors["Notes"] = "Keep the notes to 200 characters or fewer.";
        }
        if (!string.IsNullOrEmpty(shape) && !Catalog.IsShape(shape))
        {
            errors["Shape"] = "Choose a picture from the list.";
        }
        return errors;
    }
}

/// <summary>Checks the check-out form, in the same way.</summary>
public static class LoanRules
{
    public static Dictionary<string, string> Check(string? team, DateOnly? dueBack, DateOnly today)
    {
        var errors = new Dictionary<string, string>();

        if (team is null || !Catalog.Teams.Contains(team))
        {
            errors["Team"] = "Choose who is borrowing it.";
        }

        if (dueBack is null)
        {
            errors["DueBack"] = "Enter the date it is due back.";
        }
        else if (dueBack < today)
        {
            errors["DueBack"] = "The due date cannot be in the past.";
        }

        return errors;
    }
}