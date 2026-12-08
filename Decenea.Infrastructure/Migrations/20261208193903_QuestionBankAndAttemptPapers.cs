using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace Decenea.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QuestionBankAndAttemptPapers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "Questions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CurrentVersionNumber",
                table: "Questions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<List<string>>(
                name: "Tags",
                table: "Questions",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "SearchVector",
                table: "Questions",
                type: "tsvector",
                nullable: true,
                computedColumnSql: "to_tsvector('simple', coalesce(\"Title\", '') || ' ' || coalesce(\"Description\", ''))",
                stored: true);

            migrationBuilder.CreateTable(
                name: "QuestionVersions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    QuestionId = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    QuestionType = table.Column<int>(type: "integer", nullable: false),
                    SerializedUnAnsweredContent = table.Column<string>(type: "jsonb", nullable: false),
                    SerializedAnsweredContent = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    LastModifiedByTimestampUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByTimestampUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LastModifiedBy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionVersions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AttemptQuestions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    TestUserId = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    QuestionId = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    QuestionVersionId = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Weight = table.Column<double>(type: "double precision", nullable: false),
                    SerializedContent = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttemptQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttemptQuestions_QuestionVersions_QuestionVersionId",
                        column: x => x.QuestionVersionId,
                        principalTable: "QuestionVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttemptQuestions_TestUsers_TestUserId",
                        column: x => x.TestUserId,
                        principalTable: "TestUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SearchVector",
                table: "Questions",
                column: "SearchVector")
                .Annotation("Npgsql:IndexMethod", "GIN");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_Tags",
                table: "Questions",
                column: "Tags")
                .Annotation("Npgsql:IndexMethod", "GIN");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptQuestions_QuestionVersionId",
                table: "AttemptQuestions",
                column: "QuestionVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttemptQuestions_TestUserId_QuestionId",
                table: "AttemptQuestions",
                columns: new[] { "TestUserId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestionVersions_QuestionId_Number",
                table: "QuestionVersions",
                columns: new[] { "QuestionId", "Number" },
                unique: true);

            // Existing questions become version 1; existing attempts get a paper built from their test as it is now.
            migrationBuilder.Sql("""
                INSERT INTO "QuestionVersions" ("Id", "QuestionId", "Number", "Title", "Description", "QuestionType",
                    "SerializedUnAnsweredContent", "SerializedAnsweredContent", "Version",
                    "CreatedBy", "CreatedByTimestampUtc", "LastModifiedBy", "LastModifiedByTimestampUtc")
                SELECT upper(substr(md5(random()::text || clock_timestamp()::text || q."Id"), 1, 26)), q."Id", 1, q."Title", q."Description",
                       q."QuestionType", q."SerializedUnAnsweredContent", coalesce(a."SerializedAnsweredContent", q."SerializedUnAnsweredContent"),
                       substr(md5(random()::text), 1, 8), 'migration', now(), 'migration', now()
                FROM "Questions" q
                LEFT JOIN "QuestionAnswers" a ON a."QuestionId" = q."Id";

                UPDATE "Questions" SET "CurrentVersionNumber" = 1;

                INSERT INTO "AttemptQuestions" ("Id", "TestUserId", "QuestionId", "QuestionVersionId", "Position", "Weight",
                    "SerializedContent", "Version")
                SELECT upper(substr(md5(random()::text || clock_timestamp()::text || u."Id" || tq."QuestionId"), 1, 26)),
                       u."Id", tq."QuestionId", v."Id",
                       (row_number() OVER (PARTITION BY u."Id" ORDER BY tq."Order" NULLS LAST, tq."QuestionId")) - 1,
                       coalesce(tq."Weight", 1), v."SerializedUnAnsweredContent", substr(md5(random()::text), 1, 8)
                FROM "TestUsers" u
                JOIN "TestQuestions" tq ON tq."TestId" = u."TestId"
                JOIN "QuestionVersions" v ON v."QuestionId" = tq."QuestionId" AND v."Number" = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttemptQuestions");

            migrationBuilder.DropTable(
                name: "QuestionVersions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_SearchVector",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_Tags",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SearchVector",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "CurrentVersionNumber",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "Tags",
                table: "Questions");
        }
    }
}
