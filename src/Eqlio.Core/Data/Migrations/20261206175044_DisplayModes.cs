using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261206175044_DisplayModes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string[]>(
            name: "SkippedModes",
            table: "ScanPages",
            type: "text[]",
            nullable: true);

        migrationBuilder.AddColumn<string[]>(
            name: "Modes",
            table: "ScanIssues",
            type: "text[]",
            nullable: false,
            // Findings stored before the extra modes were all made in the default mode.
            defaultValue: new[] { "default" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SkippedModes",
            table: "ScanPages");

        migrationBuilder.DropColumn(
            name: "Modes",
            table: "ScanIssues");
    }
}
