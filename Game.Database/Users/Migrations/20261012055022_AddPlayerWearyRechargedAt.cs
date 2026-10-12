using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Users.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerWearyRechargedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "WearyRechargedAt",
                table: "Player",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.Sql("UPDATE [Player] SET [WearyRechargedAt] = SYSDATETIME()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WearyRechargedAt",
                table: "Player");
        }
    }
}
