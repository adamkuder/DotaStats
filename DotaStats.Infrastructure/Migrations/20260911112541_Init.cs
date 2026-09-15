using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotaStats.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Heroes",
                columns: table => new
                {
                    HeroId = table.Column<int>(type: "int", nullable: false),
                    InternalName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LocalizedName = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Heroes", x => x.HeroId);
                });

            migrationBuilder.CreateTable(
                name: "Matches",
                columns: table => new
                {
                    MatchId = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    GameMode = table.Column<int>(type: "int", nullable: false),
                    LobbyType = table.Column<int>(type: "int", nullable: false),
                    RadiantWin = table.Column<bool>(type: "bit", nullable: true),
                    PatchId = table.Column<int>(type: "int", nullable: true),
                    FetchedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DataStatus = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matches", x => x.MatchId);
                });

            migrationBuilder.CreateTable(
                name: "Player",
                columns: table => new
                {
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    SteamId64 = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    PersonaName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AvatarUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RankTier = table.Column<int>(type: "int", nullable: true),
                    ProfileFetchedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Player", x => x.AccountId);
                });

            migrationBuilder.CreateTable(
                name: "MatchPlayers",
                columns: table => new
                {
                    MatchId = table.Column<long>(type: "bigint", nullable: false),
                    PlayerSlot = table.Column<short>(type: "smallint", nullable: false),
                    AccountId = table.Column<long>(type: "bigint", nullable: true),
                    HeroId = table.Column<int>(type: "int", nullable: false),
                    Kills = table.Column<int>(type: "int", nullable: true),
                    Deaths = table.Column<int>(type: "int", nullable: true),
                    Assists = table.Column<int>(type: "int", nullable: true),
                    GoldPerMin = table.Column<int>(type: "int", nullable: true),
                    XpPerMin = table.Column<int>(type: "int", nullable: true),
                    LastHits = table.Column<int>(type: "int", nullable: true),
                    Denies = table.Column<int>(type: "int", nullable: true),
                    HeroDamage = table.Column<long>(type: "bigint", nullable: true),
                    TowerDamage = table.Column<long>(type: "bigint", nullable: true),
                    HeroHealing = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchPlayers", x => new { x.MatchId, x.PlayerSlot });
                    table.ForeignKey(
                        name: "FK_MatchPlayers_Heroes_HeroId",
                        column: x => x.HeroId,
                        principalTable: "Heroes",
                        principalColumn: "HeroId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchPlayers_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "MatchId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MatchPlayers_Player_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Player",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlayerSyncStates",
                columns: table => new
                {
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSuccessfulSyncAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NextSyncAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    BackfillOffset = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerSyncStates", x => x.AccountId);
                    table.ForeignKey(
                        name: "FK_PlayerSyncStates_Player_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Player",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_AccountId",
                table: "MatchPlayers",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchPlayers_HeroId",
                table: "MatchPlayers",
                column: "HeroId");

            migrationBuilder.CreateIndex(
                name: "IX_Player_SteamId64",
                table: "Player",
                column: "SteamId64",
                unique: true,
                filter: "[SteamId64] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MatchPlayers");

            migrationBuilder.DropTable(
                name: "PlayerSyncStates");

            migrationBuilder.DropTable(
                name: "Heroes");

            migrationBuilder.DropTable(
                name: "Matches");

            migrationBuilder.DropTable(
                name: "Player");
        }
    }
}
