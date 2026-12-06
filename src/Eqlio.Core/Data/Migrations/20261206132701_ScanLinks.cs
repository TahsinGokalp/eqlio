using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261206132701_ScanLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ScanLinks",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                External = table.Column<bool>(type: "boolean", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Problem = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: true),
                HttpStatus = table.Column<int>(type: "integer", nullable: true),
                FinalUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Redirects = table.Column<int>(type: "integer", nullable: false),
                FoundAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanLinks_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ScanLinkOccurrences",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LinkId = table.Column<long>(type: "bigint", nullable: false),
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                SkipLink = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanLinkOccurrences", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanLinkOccurrences_ScanLinks_LinkId",
                    column: x => x.LinkId,
                    principalTable: "ScanLinks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ScanLinkOccurrences_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanLinkOccurrences_LinkId_PageId",
            table: "ScanLinkOccurrences",
            columns: new[] { "LinkId", "PageId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ScanLinkOccurrences_PageId",
            table: "ScanLinkOccurrences",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanLinks_ScanId_Status",
            table: "ScanLinks",
            columns: new[] { "ScanId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_ScanLinks_ScanId_Url",
            table: "ScanLinks",
            columns: new[] { "ScanId", "Url" },
            unique: true);

        // Projects take the default, links checked; scans made before did not check them.
        foreach (var (table, value) in new[] { ("Projects", "true"), ("Scans", "false") })
        {
            migrationBuilder.Sql($$"""
                UPDATE "{{table}}" SET "Settings" = "Settings" || '{"CheckLinks": {{value}}, "CheckExternalLinks": {{value}}}'::jsonb
                WHERE "Settings" IS NOT NULL AND NOT ("Settings" ? 'CheckLinks')
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ScanLinkOccurrences");

        migrationBuilder.DropTable(
            name: "ScanLinks");
    }
}
