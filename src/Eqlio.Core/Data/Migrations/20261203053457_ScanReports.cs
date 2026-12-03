using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203053457_ScanReports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ScanReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                HtmlPath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                PdfPath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                HtmlBytes = table.Column<long>(type: "bigint", nullable: true),
                PdfBytes = table.Column<long>(type: "bigint", nullable: true),
                HtmlMilliseconds = table.Column<int>(type: "integer", nullable: true),
                PdfMilliseconds = table.Column<int>(type: "integer", nullable: true),
                IssueCount = table.Column<int>(type: "integer", nullable: true),
                Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanReports_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanReports_ScanId_CreatedAt",
            table: "ScanReports",
            columns: new[] { "ScanId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ScanReports");
    }
}
