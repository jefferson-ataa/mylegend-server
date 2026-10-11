using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Templates.Migrations
{
    /// <inheritdoc />
    public partial class AddNewbie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NewbieNode",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    NodeId = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActionParams = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Conditions = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConditionParams = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConditionInverted = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConditionSymbol = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SkipConditions = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SkipConditionParams = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SkipConditionInverted = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SkipConditionSymbol = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackConditions = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackConditionParams = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackConditionInverted = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackConditionSymbol = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DelayTime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedWaitForComplete = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SaveId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NextId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Desc = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewbieNode", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "NewbiePreload",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    FromId = table.Column<int>(type: "int", nullable: false),
                    ToId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewbiePreload", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "NewbiePreloadResource",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    PreloadRowNumber = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewbiePreloadResource", x => x.RowNumber);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NewbieNode_NodeId",
                table: "NewbieNode",
                column: "NodeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NewbieNode");

            migrationBuilder.DropTable(
                name: "NewbiePreload");

            migrationBuilder.DropTable(
                name: "NewbiePreloadResource");
        }
    }
}
