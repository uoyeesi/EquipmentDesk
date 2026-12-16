namespace EquipmentDesk.Core;

/// <summary>
/// The made-up equipment the demo starts with. Due dates are set relative to
/// today, so there is always something on loan and something overdue.
/// </summary>
public static class DemoData
{
    public static List<Item> Create(DateOnly today)
    {
        var items = new List<Item>();

        Item Add(string name, string category, string location, string shape)
        {
            var item = new Item(name, category, location, shape: shape);
            items.Add(item);
            return item;
        }

        // Every loan here went out a week before it is due.
        void Lend(Item item, string team, int dueInDays)
        {
            item.CheckOut(team, today.AddDays(dueInDays), today.AddDays(dueInDays - 7));
        }

        Lend(Add("Projector", "Audio and video", "Storage room B", "projector"), "Training team", 2);
        Add("Conference speakerphone", "Audio and video", "Front desk", "speakerphone");
        Lend(Add("Loaner laptop, 14 inch", "Computers", "IT closet", "laptop"), "Finance team", -3);
        Add("Loaner laptop, 15 inch", "Computers", "IT closet", "laptop");
        Add("Label printer", "Office", "Mail room", "printer").SendForRepair();
        Add("Portable whiteboard", "Office", "Storage room B", "whiteboard");
        Lend(Add("Hand truck", "Facilities", "Loading dock", "handtruck"), "Facilities team", 0);
        Add("Step ladder", "Facilities", "Loading dock", "ladder");
        Lend(Add("Webcam kit", "Audio and video", "Front desk", "webcam"), "Front desk team", 5);
        Add("Document scanner", "Office", "Mail room", "scanner");
        Add("Sign-in tablet", "Computers", "Front desk", "tablet").SendForRepair();
        Lend(Add("Extension cord reel", "Facilities", "Storage room B", "reel"), "Events team", -1);

        return items;
    }
}