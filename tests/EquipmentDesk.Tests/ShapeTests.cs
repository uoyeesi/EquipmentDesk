using EquipmentDesk.Core;
using Xunit;

namespace EquipmentDesk.Tests;

public class ShapeTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void A_new_item_gets_the_plain_box_unless_told_otherwise()
    {
        Assert.Equal("box", new Item("Crate", "Office", "Mail room").Shape);
        Assert.Equal("laptop", new Item("Laptop", "Computers", "IT closet", shape: "laptop").Shape);
    }

    [Fact]
    public void A_picture_that_does_not_exist_becomes_the_plain_box()
    {
        Assert.Equal("box", new Item("Crate", "Office", "Mail room", shape: "spaceship").Shape);
    }

    [Fact]
    public void Updating_changes_the_picture_only_when_one_is_given()
    {
        var item = new Item("Laptop", "Computers", "IT closet", shape: "laptop");

        item.Update("Laptop", "Computers", "IT closet", "");
        Assert.Equal("laptop", item.Shape);

        item.Update("Laptop", "Computers", "IT closet", "", "tablet");
        Assert.Equal("tablet", item.Shape);
    }

    [Fact]
    public void The_form_rules_refuse_a_picture_that_is_not_on_the_list()
    {
        var errors = ItemRules.Check("Crate", "Office", "Mail room", null, "spaceship");

        Assert.Equal("Choose a picture from the list.", Assert.Single(errors).Value);
        Assert.Empty(ItemRules.Check("Crate", "Office", "Mail room", null, "ladder"));
        Assert.Empty(ItemRules.Check("Crate", "Office", "Mail room", null, ""));
    }

    [Fact]
    public void Every_demo_item_has_its_own_kind_of_picture()
    {
        foreach (var item in DemoData.Create(Today))
        {
            Assert.True(Catalog.IsShape(item.Shape), item.Name);
            Assert.NotEqual(Catalog.DefaultShape, item.Shape);
        }
    }

    [Fact]
    public void Picture_keys_are_unique_lowercase_words()
    {
        var keys = Catalog.Shapes.Select(shape => shape.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.All(keys, key => Assert.Matches("^[a-z]+$", key));
        Assert.Contains(Catalog.DefaultShape, keys);
    }
}