using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203140422_ScanProblems : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Problem",
            table: "Scans",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Problem",
            table: "ScanPages",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ViewportProblems",
            table: "ScanPages",
            type: "jsonb",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Problem",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Problem",
            table: "ScanPages");

        migrationBuilder.DropColumn(
            name: "ViewportProblems",
            table: "ScanPages");
    }
}
