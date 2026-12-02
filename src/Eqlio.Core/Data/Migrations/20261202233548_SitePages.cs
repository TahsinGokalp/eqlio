using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261202233548_SitePages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Attempts",
            table: "Scans",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "CancelRequested",
            table: "Scans",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "HeartbeatAt",
            table: "Scans",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "LimitReached",
            table: "Scans",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "Mode",
            table: "Scans",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Page");

        migrationBuilder.AddColumn<string>(
            name: "Settings",
            table: "Scans",
            type: "jsonb",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.AddColumn<long>(
            name: "PageId",
            table: "ScanIssues",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ScanPages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Depth = table.Column<int>(type: "integer", nullable: false),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Reason = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                HttpStatus = table.Column<int>(type: "integer", nullable: true),
                FinalUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanPages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanPages_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Scans_Status",
            table: "Scans",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_ScanIssues_PageId",
            table: "ScanIssues",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanPages_ScanId_Sequence",
            table: "ScanPages",
            columns: new[] { "ScanId", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_ScanPages_ScanId_Url",
            table: "ScanPages",
            columns: new[] { "ScanId", "Url" },
            unique: true);

        // Projects get the new crawl settings with their defaults; every existing scan keeps a copy of its
        // project's settings and gets one page holding its results.
        migrationBuilder.Sql("""
            UPDATE "Projects"
            SET "Settings" = "Settings" || '{"UseSitemap":true,"FollowLinks":true,"MaxDepth":10,"RespectRobotsTxt":true,"RequestDelayMs":500}'::jsonb;

            UPDATE "Scans" AS scan
            SET "Settings" = project."Settings"
            FROM "Projects" AS project
            WHERE project."Id" = scan."ProjectId";

            INSERT INTO "ScanPages" ("ScanId", "Url", "Depth", "Sequence", "Status", "Reason", "Title", "Error", "FinishedAt")
            SELECT "Id", "Url", 0, 0, "Status",
                   CASE WHEN "Status" = 'Failed' THEN 'LoadFailed' END,
                   left("PageTitle", 500), left("Error", 1000), "FinishedAt"
            FROM "Scans"
            WHERE "Status" IN ('Completed', 'Failed');

            UPDATE "ScanIssues" AS issue
            SET "PageId" = page."Id"
            FROM "ScanPages" AS page
            WHERE page."ScanId" = issue."ScanId";
            """);

        migrationBuilder.AddForeignKey(
            name: "FK_ScanIssues_ScanPages_PageId",
            table: "ScanIssues",
            column: "PageId",
            principalTable: "ScanPages",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ScanIssues_ScanPages_PageId",
            table: "ScanIssues");

        migrationBuilder.DropTable(
            name: "ScanPages");

        migrationBuilder.DropIndex(
            name: "IX_Scans_Status",
            table: "Scans");

        migrationBuilder.DropIndex(
            name: "IX_ScanIssues_PageId",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "Attempts",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "CancelRequested",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "HeartbeatAt",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "LimitReached",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Mode",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Settings",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "PageId",
            table: "ScanIssues");
    }
}
