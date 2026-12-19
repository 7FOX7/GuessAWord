using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations;

/// <inheritdoc />
public partial class _20261218225100_AddReactions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Reactions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReactionType = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                TriedWordId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reactions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reactions_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Reactions_TriedWords_TriedWordId",
                    column: x => x.TriedWordId,
                    principalTable: "TriedWords",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Reactions_TriedWordId",
            table: "Reactions",
            column: "TriedWordId");

        migrationBuilder.CreateIndex(
            name: "IX_Reactions_UserId_TriedWordId",
            table: "Reactions",
            columns: new[] { "UserId", "TriedWordId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Reactions");
    }
}
