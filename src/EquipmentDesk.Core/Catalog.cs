namespace EquipmentDesk.Core;

/// <summary>The fixed lists the forms choose from.</summary>
public static class Catalog
{
    public static readonly IReadOnlyList<string> Categories =
        ["Audio and video", "Computers", "Facilities", "Office"];

    public static readonly IReadOnlyList<string> Teams =
        ["Events team", "Facilities team", "Finance team", "Front desk team", "Training team"];
}