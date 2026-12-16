namespace EquipmentDesk.Core;

/// <summary>A 3D picture an item can have. The key is what is stored, and what viewer.js draws.</summary>
public record Shape(string Key, string Label);

/// <summary>The fixed lists the forms choose from.</summary>
public static class Catalog
{
    public static readonly IReadOnlyList<string> Categories =
        ["Audio and video", "Computers", "Facilities", "Office"];

    public static readonly IReadOnlyList<string> Teams =
        ["Events team", "Facilities team", "Finance team", "Front desk team", "Training team"];

    public const string DefaultShape = "box";

    public static readonly IReadOnlyList<Shape> Shapes =
    [
        new("box", "Plain box"),
        new("projector", "Projector"),
        new("speakerphone", "Speakerphone"),
        new("laptop", "Laptop"),
        new("printer", "Printer"),
        new("whiteboard", "Whiteboard"),
        new("handtruck", "Hand truck"),
        new("ladder", "Step ladder"),
        new("webcam", "Webcam"),
        new("scanner", "Scanner"),
        new("tablet", "Tablet on a stand"),
        new("reel", "Cord reel"),
    ];

    public static bool IsShape(string? key)
    {
        return key is not null && Shapes.Any(shape => shape.Key == key);
    }

    public static string ShapeLabel(string key)
    {
        return Shapes.FirstOrDefault(shape => shape.Key == key)?.Label ?? "Plain box";
    }
}