using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Decenea.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ManualReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AutoGradedAt",
                table: "TestUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsReview",
                table: "TestAnswers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "TestAnswers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedBy",
                table: "TestAnswers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewerComment",
                table: "TestAnswers",
                type: "text",
                nullable: true);

            // Attempts graded before manual review existed were graded automatically.
            migrationBuilder.Sql("""UPDATE "TestUsers" SET "AutoGradedAt" = "GradedAt" WHERE "GradedAt" IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutoGradedAt",
                table: "TestUsers");

            migrationBuilder.DropColumn(
                name: "NeedsReview",
                table: "TestAnswers");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "TestAnswers");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "TestAnswers");

            migrationBuilder.DropColumn(
                name: "ReviewerComment",
                table: "TestAnswers");
        }
    }
}
