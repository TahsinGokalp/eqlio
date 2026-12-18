using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261210181412_AiReview : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AiReview",
            table: "OrganizationSettings",
            type: "jsonb",
            nullable: false,
            defaultValue: "{\"AltText\":true,\"Links\":true,\"Headings\":true,\"PlainLanguage\":true}");

        migrationBuilder.AddColumn<string>(
            name: "AiReview",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "AiReviewFindingId",
            table: "Issues",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AiReviewRuns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Kinds = table.Column<string>(type: "jsonb", nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AuditId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                RequestsPlanned = table.Column<int>(type: "integer", nullable: false),
                RequestsSent = table.Column<int>(type: "integer", nullable: false),
                SignedInConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                RequestedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiReviewRuns", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiReviewRuns_AspNetUsers_RequestedById",
                    column: x => x.RequestedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AiReviewRuns_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AiReviewRuns_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AiReviewFindings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RunId = table.Column<Guid>(type: "uuid", nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Selector = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Excerpt = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Problem = table.Column<string>(type: "character varying(1001)", maxLength: 1001, nullable: false),
                Suggestion = table.Column<string>(type: "character varying(1001)", maxLength: 1001, nullable: true),
                Confidence = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ImagePath = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: true),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ReviewedById = table.Column<Guid>(type: "uuid", nullable: true),
                ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiReviewFindings", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiReviewFindings_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AiReviewFindings_AiReviewRuns_RunId",
                    column: x => x.RunId,
                    principalTable: "AiReviewRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AiReviewFindings_AspNetUsers_ReviewedById",
                    column: x => x.ReviewedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AiReviewFindings_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AiReviewPages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RunId = table.Column<Guid>(type: "uuid", nullable: false),
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Kinds = table.Column<string>(type: "jsonb", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Error = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Content = table.Column<string>(type: "jsonb", nullable: true),
                Outcomes = table.Column<string>(type: "jsonb", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiReviewPages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiReviewPages_AiReviewRuns_RunId",
                    column: x => x.RunId,
                    principalTable: "AiReviewRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AiReviewPages_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Issues_AiReviewFindingId",
            table: "Issues",
            column: "AiReviewFindingId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewFindings_PageId",
            table: "AiReviewFindings",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewFindings_ProviderId",
            table: "AiReviewFindings",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewFindings_ReviewedById",
            table: "AiReviewFindings",
            column: "ReviewedById");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewFindings_RunId",
            table: "AiReviewFindings",
            column: "RunId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewFindings_ScanId_Status",
            table: "AiReviewFindings",
            columns: new[] { "ScanId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewPages_PageId",
            table: "AiReviewPages",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewPages_RunId_PageId",
            table: "AiReviewPages",
            columns: new[] { "RunId", "PageId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewRuns_AuditId",
            table: "AiReviewRuns",
            column: "AuditId");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewRuns_RequestedById",
            table: "AiReviewRuns",
            column: "RequestedById");

        migrationBuilder.CreateIndex(
            name: "IX_AiReviewRuns_ScanId_CreatedAt",
            table: "AiReviewRuns",
            columns: new[] { "ScanId", "CreatedAt" });

        migrationBuilder.AddForeignKey(
            name: "FK_Issues_AiReviewFindings_AiReviewFindingId",
            table: "Issues",
            column: "AiReviewFindingId",
            principalTable: "AiReviewFindings",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Issues_AiReviewFindings_AiReviewFindingId",
            table: "Issues");

        migrationBuilder.DropTable(
            name: "AiReviewFindings");

        migrationBuilder.DropTable(
            name: "AiReviewPages");

        migrationBuilder.DropTable(
            name: "AiReviewRuns");

        migrationBuilder.DropIndex(
            name: "IX_Issues_AiReviewFindingId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "AiReview",
            table: "OrganizationSettings");

        migrationBuilder.DropColumn(
            name: "AiReview",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "AiReviewFindingId",
            table: "Issues");
    }
}
