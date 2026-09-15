using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotaStats.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PlayerMatchSumaryMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerMatchSummaries",
                columns: table => new
                {
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    Wins = table.Column<long>(type: "bigint", nullable: false),
                    Losses = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerMatchSummaries", x => x.AccountId);
                    table.ForeignKey(
                        name: "FK_PlayerMatchSummaries_Player_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Player",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerMatchSummaries");
        }
    }
}
