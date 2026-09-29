using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotaStats.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ExpandMatchAndHeroData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PersonaName",
                table: "MatchPlayers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "Matches",
                type: "datetimeoffset",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

            migrationBuilder.AlterColumn<int>(
                name: "DurationSeconds",
                table: "Matches",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "DireScore",
                table: "Matches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RadiantScore",
                table: "Matches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttackRange",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttackType",
                table: "Heroes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseAgility",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseAttackMax",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseAttackMin",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseIntelligence",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseStrength",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FetchedAt",
                table: "Heroes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Heroes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MoveSpeed",
                table: "Heroes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimaryAttribute",
                table: "Heroes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Roles",
                table: "Heroes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.CreateTable(
                name: "PlayerHeroStats",
                columns: table => new
                {
                    AccountId = table.Column<long>(type: "bigint", nullable: false),
                    HeroId = table.Column<int>(type: "int", nullable: false),
                    Games = table.Column<long>(type: "bigint", nullable: false),
                    Wins = table.Column<long>(type: "bigint", nullable: false),
                    LastPlayedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FetchedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerHeroStats", x => new { x.AccountId, x.HeroId });
                    table.ForeignKey(
                        name: "FK_PlayerHeroStats_Heroes_HeroId",
                        column: x => x.HeroId,
                        principalTable: "Heroes",
                        principalColumn: "HeroId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerHeroStats_Player_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Player",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerHeroStats_HeroId",
                table: "PlayerHeroStats",
                column: "HeroId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerHeroStats");

            migrationBuilder.DropColumn(
                name: "PersonaName",
                table: "MatchPlayers");

            migrationBuilder.DropColumn(
                name: "DireScore",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "RadiantScore",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "AttackRange",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "AttackType",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "BaseAgility",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "BaseAttackMax",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "BaseAttackMin",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "BaseIntelligence",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "BaseStrength",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "FetchedAt",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "MoveSpeed",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "PrimaryAttribute",
                table: "Heroes");

            migrationBuilder.DropColumn(
                name: "Roles",
                table: "Heroes");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StartedAt",
                table: "Matches",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DurationSeconds",
                table: "Matches",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
