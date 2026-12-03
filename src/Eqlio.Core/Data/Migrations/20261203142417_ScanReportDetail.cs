using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203142417_ScanReportDetail : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Detail",
            table: "ScanReports",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Full");

        migrationBuilder.AddColumn<string>(
            name: "InstallationUrl",
            table: "ScanReports",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Detail",
            table: "ScanReports");

        migrationBuilder.DropColumn(
            name: "InstallationUrl",
            table: "ScanReports");
    }
}
