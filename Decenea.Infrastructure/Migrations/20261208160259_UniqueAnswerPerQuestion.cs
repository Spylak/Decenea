using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Decenea.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniqueAnswerPerQuestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TestAnswers_TestUserId",
                table: "TestAnswers");

            migrationBuilder.CreateIndex(
                name: "IX_TestAnswers_TestUserId_QuestionId",
                table: "TestAnswers",
                columns: new[] { "TestUserId", "QuestionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TestAnswers_TestUserId_QuestionId",
                table: "TestAnswers");

            migrationBuilder.CreateIndex(
                name: "IX_TestAnswers_TestUserId",
                table: "TestAnswers",
                column: "TestUserId");
        }
    }
}
