using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddASourceWordAndAdjustConfigurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Text",
                table: "TriedWords",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "SourceWords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Text = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MonthIndex = table.Column<int>(type: "int", nullable: false),
                    YearIndex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceWords", x => x.Id);
                    table.CheckConstraint("CK_SourceWords_MonthIndex", "[MonthIndex] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_SourceWords_YearIndex", "[YearIndex] BETWEEN 1000 AND 9999");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SourceWords");

            migrationBuilder.AlterColumn<string>(
                name: "Text",
                table: "TriedWords",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }
    }
}
