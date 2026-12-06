using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205024325_ImportantPagePatterns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Settings stored before important page patterns have none.
        foreach (var table in new[] { "Projects", "Scans" })
        {
            migrationBuilder.Sql($$"""
                UPDATE "{{table}}" SET "Settings" = "Settings" || '{"ImportantPatterns": []}'::jsonb
                WHERE "Settings" IS NOT NULL AND NOT ("Settings" ? 'ImportantPatterns')
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Projects", "Scans" })
        {
            migrationBuilder.Sql($"""UPDATE "{table}" SET "Settings" = "Settings" - 'ImportantPatterns' WHERE "Settings" IS NOT NULL""");
        }
    }
}
