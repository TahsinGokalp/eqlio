using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204204936_KeyboardChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ScanPageKeyboards",
            columns: table => new
            {
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Data = table.Column<string>(type: "jsonb", nullable: false),
                ScreenshotPath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanPageKeyboards", x => x.PageId);
                table.ForeignKey(
                    name: "FK_ScanPageKeyboards_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        // Projects take the default, keyboard checks on; scans made before them did not run them.
        foreach (var (table, value) in new[] { ("Projects", "true"), ("Scans", "false") })
        {
            migrationBuilder.Sql($$"""
                UPDATE "{{table}}" SET "Settings" = "Settings" || '{"KeyboardChecks": {{value}}}'::jsonb
                WHERE "Settings" IS NOT NULL AND NOT ("Settings" ? 'KeyboardChecks')
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ScanPageKeyboards");
    }
}
