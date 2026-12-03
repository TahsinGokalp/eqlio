using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203003047_Viewports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string[]>(
            name: "Viewports",
            table: "ScanPages",
            type: "text[]",
            nullable: false,
            defaultValue: new string[0]);

        // Pages and issues stored so far were checked at desktop size only.
        migrationBuilder.Sql("""UPDATE "ScanPages" SET "Viewports" = ARRAY['desktop'] WHERE "Status" = 'Completed'""");

        migrationBuilder.AddColumn<string[]>(
            name: "Viewports",
            table: "ScanIssues",
            type: "text[]",
            nullable: false,
            defaultValue: new[] { "desktop" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Viewports",
            table: "ScanPages");

        migrationBuilder.DropColumn(
            name: "Viewports",
            table: "ScanIssues");
    }
}
