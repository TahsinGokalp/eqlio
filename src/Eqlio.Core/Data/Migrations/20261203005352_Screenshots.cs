using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203005352_Screenshots : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ScreenshotPath",
            table: "ScanPages",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ScreenshotPath",
            table: "ScanIssues",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ScreenshotSkip",
            table: "ScanIssues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        // Settings stored so far take the default: no full-page screenshots.
        foreach (var table in new[] { "Projects", "Scans" })
        {
            migrationBuilder.Sql($$"""
                UPDATE "{{table}}" SET "Settings" = "Settings" || '{"FullPageScreenshots": false}'::jsonb
                WHERE "Settings" IS NOT NULL AND NOT ("Settings" ? 'FullPageScreenshots')
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ScreenshotPath",
            table: "ScanPages");

        migrationBuilder.DropColumn(
            name: "ScreenshotPath",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "ScreenshotSkip",
            table: "ScanIssues");
    }
}
