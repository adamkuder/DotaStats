using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotaStats.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchPlayerBuild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Build",
                table: "MatchPlayers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DetailsVersion",
                table: "Matches",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Build",
                table: "MatchPlayers");

            migrationBuilder.DropColumn(
                name: "DetailsVersion",
                table: "Matches");
        }
    }
}
