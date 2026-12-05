using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205103854_ReportShares : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReportShares",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                ScanReportId = table.Column<Guid>(type: "uuid", nullable: true),
                AuditReportId = table.Column<Guid>(type: "uuid", nullable: true),
                Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedByEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastAccessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                AccessCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReportShares", x => x.Id);
                table.CheckConstraint("CK_ReportShares_OneReport", "(\"ScanReportId\" IS NULL) <> (\"AuditReportId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_ReportShares_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ReportShares_AuditReports_AuditReportId",
                    column: x => x.AuditReportId,
                    principalTable: "AuditReports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ReportShares_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ReportShares_ScanReports_ScanReportId",
                    column: x => x.ScanReportId,
                    principalTable: "ScanReports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_AuditReportId",
            table: "ReportShares",
            column: "AuditReportId");

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_CreatedById",
            table: "ReportShares",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_Hash",
            table: "ReportShares",
            column: "Hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_ProjectId_CreatedAt",
            table: "ReportShares",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_ScanReportId",
            table: "ReportShares",
            column: "ScanReportId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReportShares");
    }
}
