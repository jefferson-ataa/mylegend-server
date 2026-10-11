using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Users.Migrations
{
    /// <inheritdoc />
    public partial class AddCastleResources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Crystals",
                table: "Castle",
                type: "int",
                nullable: false,
                defaultValue: 1000);

            migrationBuilder.AddColumn<int>(
                name: "Gold",
                table: "Castle",
                type: "int",
                nullable: false,
                defaultValue: 10000);

            migrationBuilder.AddColumn<DateTime>(
                name: "GoldAccruedAt",
                table: "Castle",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Crystals",
                table: "Castle");

            migrationBuilder.DropColumn(
                name: "Gold",
                table: "Castle");

            migrationBuilder.DropColumn(
                name: "GoldAccruedAt",
                table: "Castle");
        }
    }
}
