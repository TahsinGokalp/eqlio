using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <summary>
/// Stores with each completed scan what changed since the project's completed scan before it: the issues that are
/// new, fixed, found again or back. Scans finished before this have no stored comparison; it is computed on request.
/// </summary>
public partial class _20261204071127_ScanComparison : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ComparedAt",
            table: "Scans",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ComparedPageCount",
            table: "Scans",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ComparedScanId",
            table: "Scans",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ScanChanges",
            columns: table => new
            {
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                IssueId = table.Column<long>(type: "bigint", nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanChanges", x => new { x.ScanId, x.IssueId });
                table.ForeignKey(
                    name: "FK_ScanChanges_Issues_IssueId",
                    column: x => x.IssueId,
                    principalTable: "Issues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ScanChanges_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Scans_ComparedScanId",
            table: "Scans",
            column: "ComparedScanId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanChanges_IssueId",
            table: "ScanChanges",
            column: "IssueId");

        migrationBuilder.AddForeignKey(
            name: "FK_Scans_Scans_ComparedScanId",
            table: "Scans",
            column: "ComparedScanId",
            principalTable: "Scans",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Scans_Scans_ComparedScanId",
            table: "Scans");

        migrationBuilder.DropTable(
            name: "ScanChanges");

        migrationBuilder.DropIndex(
            name: "IX_Scans_ComparedScanId",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "ComparedAt",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "ComparedPageCount",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "ComparedScanId",
            table: "Scans");
    }
}
