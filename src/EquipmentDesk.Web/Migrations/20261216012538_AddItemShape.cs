using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentDesk.Web.Migrations;

/// <inheritdoc />
public partial class _20261216012538_AddItemShape : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Shape",
            table: "Items",
            type: "TEXT",
            maxLength: 20,
            nullable: false,
            defaultValue: "box");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Shape",
            table: "Items");
    }
}
