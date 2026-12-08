using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Decenea.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AssignmentWindowsAndAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ClosesAt",
                table: "TestGroups",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OpensAt",
                table: "TestGroups",
                type: "timestamp with time zone",
                nullable: true);

            // Keep real closing times; the old "never" sentinel (DateTime.MaxValue) becomes NULL.
            migrationBuilder.Sql("""
                UPDATE "TestGroups" SET "ClosesAt" = "EndTime" WHERE "EndTime" < '9999-01-01';
                """);

            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "TestGroups");

            migrationBuilder.AddColumn<int>(
                name: "MaxAttempts",
                table: "TestGroups",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.DropIndex(
                name: "IX_TestUsers_TestId_UserId",
                table: "TestUsers");

            migrationBuilder.AddColumn<int>(
                name: "AttemptNumber",
                table: "TestUsers",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_TestUsers_TestId_UserId_AttemptNumber",
                table: "TestUsers",
                columns: new[] { "TestId", "UserId", "AttemptNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TestUsers_TestId_UserId_AttemptNumber",
                table: "TestUsers");

            migrationBuilder.DropColumn(
                name: "AttemptNumber",
                table: "TestUsers");

            migrationBuilder.DropColumn(
                name: "ClosesAt",
                table: "TestGroups");

            migrationBuilder.DropColumn(
                name: "MaxAttempts",
                table: "TestGroups");

            migrationBuilder.DropColumn(
                name: "OpensAt",
                table: "TestGroups");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndTime",
                table: "TestGroups",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_TestUsers_TestId_UserId",
                table: "TestUsers",
                columns: new[] { "TestId", "UserId" },
                unique: true);
        }
    }
}
