using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261202230620_Projects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Projects",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                BaseUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                DefaultLanguage = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Settings = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projects", x => x.Id);
            });

        migrationBuilder.AddColumn<Guid>(
            name: "ProjectId",
            table: "Scans",
            type: "uuid",
            nullable: true);

        // Existing scans move into one project per site (scheme, host and port), named after the host,
        // with the default settings.
        migrationBuilder.Sql("""
            INSERT INTO "Projects" ("Id", "Name", "BaseUrl", "DefaultLanguage", "CreatedAt", "UpdatedAt", "Settings")
            SELECT gen_random_uuid(),
                   left(substring(site FROM '^https?://(.+)$'), 100),
                   site || '/',
                   'en',
                   first_scan,
                   now(),
                   '{"Concurrency":2,"ExcludePatterns":[],"IncludePatterns":[],"MaxPages":100,"Viewports":["desktop"],"WcagLevel":"AA","WcagVersion":"2.2"}'::jsonb
            FROM (
                SELECT substring("Url" FROM '^(https?://[^/?#]+)') AS site, min("CreatedAt") AS first_scan
                FROM "Scans"
                GROUP BY 1
            ) AS sites
            WHERE site IS NOT NULL;

            UPDATE "Scans" AS scan
            SET "ProjectId" = project."Id"
            FROM "Projects" AS project
            WHERE project."BaseUrl" = substring(scan."Url" FROM '^(https?://[^/?#]+)') || '/';

            DELETE FROM "Scans" WHERE "ProjectId" IS NULL;
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "ProjectId",
            table: "Scans",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Scans_ProjectId_CreatedAt",
            table: "Scans",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Projects_Name",
            table: "Projects",
            column: "Name");

        migrationBuilder.AddForeignKey(
            name: "FK_Scans_Projects_ProjectId",
            table: "Scans",
            column: "ProjectId",
            principalTable: "Projects",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Scans_Projects_ProjectId",
            table: "Scans");

        migrationBuilder.DropTable(
            name: "Projects");

        migrationBuilder.DropIndex(
            name: "IX_Scans_ProjectId_CreatedAt",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "ProjectId",
            table: "Scans");
    }
}
