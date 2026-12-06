using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204221924_LayoutChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BeforeScreenshotPath",
            table: "ScanIssues",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        // Projects take the default, layout checks on; scans made before them did not run them.
        foreach (var (table, value) in new[] { ("Projects", "true"), ("Scans", "false") })
        {
            migrationBuilder.Sql($$"""
                UPDATE "{{table}}" SET "Settings" = "Settings" || '{"LayoutChecks": {{value}}}'::jsonb
                WHERE "Settings" IS NOT NULL AND NOT ("Settings" ? 'LayoutChecks')
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BeforeScreenshotPath",
            table: "ScanIssues");
    }
}
