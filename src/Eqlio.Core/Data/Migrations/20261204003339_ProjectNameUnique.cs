using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <summary>
/// Makes project names unique regardless of case in the database too, so two requests at the same time cannot both
/// create a project with the same name. Names that already clash get " (2)", " (3)" and so on, oldest project first.
/// </summary>
public partial class _20261204003339_ProjectNameUnique : Migration
{
    // Kept as written here, so this migration does not change if the constant does.
    private const string IndexName = "IX_Projects_Name_Lower";

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            DECLARE
              dup record;
              n integer;
              candidate text;
            BEGIN
              FOR dup IN
                SELECT "Id", "Name" FROM (
                  SELECT "Id", "Name",
                         row_number() OVER (PARTITION BY lower("Name") ORDER BY "CreatedAt", "Id") AS position
                  FROM "Projects") ranked
                WHERE position > 1
                ORDER BY lower("Name"), position
              LOOP
                n := 2;
                LOOP
                  candidate := left(dup."Name", 100 - length(' (' || n || ')')) || ' (' || n || ')';
                  EXIT WHEN NOT EXISTS (SELECT 1 FROM "Projects" WHERE lower("Name") = lower(candidate));
                  n := n + 1;
                END LOOP;
                UPDATE "Projects" SET "Name" = candidate WHERE "Id" = dup."Id";
              END LOOP;
            END $$;
            """);
        migrationBuilder.Sql($"""CREATE UNIQUE INDEX "{IndexName}" ON "Projects" (lower("Name"))""");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"""DROP INDEX "{IndexName}" """);
    }
}
