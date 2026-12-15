using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentDesk.Web.Migrations;

/// <inheritdoc />
public partial class _20261215023908_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Items",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                Category = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Location = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Items", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Loans",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                Team = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                OutOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                DueBack = table.Column<DateOnly>(type: "TEXT", nullable: false),
                BackOn = table.Column<DateOnly>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Loans", x => x.Id);
                table.ForeignKey(
                    name: "FK_Loans_Items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "Items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Loans_ItemId",
            table: "Loans",
            column: "ItemId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Loans");

        migrationBuilder.DropTable(
            name: "Items");
    }
}
