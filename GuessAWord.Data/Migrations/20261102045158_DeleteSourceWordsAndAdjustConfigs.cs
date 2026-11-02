using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class DeleteSourceWordsAndAdjustConfigs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SourceWords");

            migrationBuilder.DropColumn(
                name: "IsEnabled",
                table: "Words");

            migrationBuilder.AddColumn<int>(
                name: "MonthIndex",
                table: "Words",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "YearIndex",
                table: "Words",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<DateTime>(
                name: "WonAtUTC",
                table: "DailyRounds",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldNullable: true);

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "StartsAtUTC",
                table: "DailyRounds",
                type: "time",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "EndsAtUTC",
                table: "DailyRounds",
                type: "time",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

            migrationBuilder.CreateIndex(
                name: "IX_Words_Text",
                table: "Words",
                column: "Text",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Words_MonthIndex",
                table: "Words",
                sql: "[MonthIndex] BETWEEN 1 AND 12");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Words_YearIndex",
                table: "Words",
                sql: "[YearIndex] BETWEEN 1000 AND 9999");

            migrationBuilder.CreateIndex(
                name: "IX_DailyRounds_RoundDateUTC",
                table: "DailyRounds",
                column: "RoundDateUTC",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Words_Text",
                table: "Words");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Words_MonthIndex",
                table: "Words");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Words_YearIndex",
                table: "Words");

            migrationBuilder.DropIndex(
                name: "IX_DailyRounds_RoundDateUTC",
                table: "DailyRounds");

            migrationBuilder.DropColumn(
                name: "MonthIndex",
                table: "Words");

            migrationBuilder.DropColumn(
                name: "YearIndex",
                table: "Words");

            migrationBuilder.AddColumn<bool>(
                name: "IsEnabled",
                table: "Words",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "WonAtUTC",
                table: "DailyRounds",
                type: "datetimeoffset",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "StartsAtUTC",
                table: "DailyRounds",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "EndsAtUTC",
                table: "DailyRounds",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time");

            migrationBuilder.CreateTable(
                name: "SourceWords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MonthIndex = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    YearIndex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceWords", x => x.Id);
                    table.CheckConstraint("CK_SourceWords_MonthIndex", "[MonthIndex] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_SourceWords_YearIndex", "[YearIndex] BETWEEN 1000 AND 9999");
                });
        }
    }
}
