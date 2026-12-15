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

        Item Add(string name, string category, string location)
        {
            var item = new Item(name, category, location);
            items.Add(item);
            return item;
        }

        // Every loan here went out a week before it is due.
        void Lend(Item item, string team, int dueInDays)
        {
            item.CheckOut(team, today.AddDays(dueInDays), today.AddDays(dueInDays - 7));
        }

        Lend(Add("Projector", "Audio and video", "Storage room B"), "Training team", 2);
        Add("Conference speakerphone", "Audio and video", "Front desk");
        Lend(Add("Loaner laptop, 14 inch", "Computers", "IT closet"), "Finance team", -3);
        Add("Loaner laptop, 15 inch", "Computers", "IT closet");
        Add("Label printer", "Office", "Mail room").SendForRepair();
        Add("Portable whiteboard", "Office", "Storage room B");
        Lend(Add("Hand truck", "Facilities", "Loading dock"), "Facilities team", 0);
        Add("Step ladder", "Facilities", "Loading dock");
        Lend(Add("Webcam kit", "Audio and video", "Front desk"), "Front desk team", 5);
        Add("Document scanner", "Office", "Mail room");
        Add("Sign-in tablet", "Computers", "Front desk").SendForRepair();
        Lend(Add("Extension cord reel", "Facilities", "Storage room B"), "Events team", -1);

        return items;
    }
}