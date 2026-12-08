using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Decenea.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ContentAsJsonb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Text -> jsonb needs an explicit cast; empty strings (the old default) become empty objects.
            foreach (var (table, column) in new[]
                     {
                         ("TestAnswers", "SerializedQuestionContent"),
                         ("Questions", "SerializedUnAnsweredContent"),
                         ("QuestionAnswers", "SerializedAnsweredContent")
                     })
            {
                migrationBuilder.Sql($$"""
                    ALTER TABLE "{{table}}" ALTER COLUMN "{{column}}" TYPE jsonb
                    USING (CASE WHEN btrim("{{column}}") = '' THEN '{}' ELSE "{{column}}" END)::jsonb;
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SerializedQuestionContent",
                table: "TestAnswers",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<string>(
                name: "SerializedUnAnsweredContent",
                table: "Questions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<string>(
                name: "SerializedAnsweredContent",
                table: "QuestionAnswers",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb");
        }
    }
}
