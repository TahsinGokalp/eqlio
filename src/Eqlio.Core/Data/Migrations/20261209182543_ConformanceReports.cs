using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209182543_ConformanceReports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ConformanceReportId",
            table: "AuditReports",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ConformanceReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Edition = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Content = table.Column<string>(type: "jsonb", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConformanceReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_ConformanceReports_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ConformanceReports_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditReports_ConformanceReportId",
            table: "AuditReports",
            column: "ConformanceReportId");

        migrationBuilder.CreateIndex(
            name: "IX_ConformanceReports_AuditId_CreatedAt",
            table: "ConformanceReports",
            columns: new[] { "AuditId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ConformanceReports_UpdatedBy",
            table: "ConformanceReports",
            column: "UpdatedBy");

        migrationBuilder.AddForeignKey(
            name: "FK_AuditReports_ConformanceReports_ConformanceReportId",
            table: "AuditReports",
            column: "ConformanceReportId",
            principalTable: "ConformanceReports",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AuditReports_ConformanceReports_ConformanceReportId",
            table: "AuditReports");

        migrationBuilder.DropTable(
            name: "ConformanceReports");

        migrationBuilder.DropIndex(
            name: "IX_AuditReports_ConformanceReportId",
            table: "AuditReports");

        migrationBuilder.DropColumn(
            name: "ConformanceReportId",
            table: "AuditReports");
    }
}
