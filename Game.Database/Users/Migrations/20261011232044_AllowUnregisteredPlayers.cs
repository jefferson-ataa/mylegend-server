using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Users.Migrations
{
    /// <inheritdoc />
    public partial class AllowUnregisteredPlayers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Player_NickName",
                table: "Player");

            migrationBuilder.CreateIndex(
                name: "IX_Player_NickName",
                table: "Player",
                column: "NickName",
                unique: true,
                filter: "[NickName] <> N''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Player_NickName",
                table: "Player");

            migrationBuilder.CreateIndex(
                name: "IX_Player_NickName",
                table: "Player",
                column: "NickName",
                unique: true);
        }
    }
}
