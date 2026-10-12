using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Users.Migrations
{
    /// <inheritdoc />
    public partial class AddPawn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Pawn",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    OwnPawns = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pawn", x => new { x.PlayerId, x.SonType });
                    table.ForeignKey(
                        name: "FK_Pawn_Player_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Player",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pawn");
        }
    }
}
