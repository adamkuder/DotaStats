using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotaStats.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDataSyncState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DataSyncStates",
                columns: table => new
                {
                    ResourceKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FetchedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ItemIds = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataSyncStates", x => x.ResourceKey);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DataSyncStates");
        }
    }
}
