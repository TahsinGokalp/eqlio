using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261215225818_AudioVersions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ReportShares_OneReport",
            table: "ReportShares");

        migrationBuilder.AddColumn<Guid>(
            name: "AudioVersionId",
            table: "ReportShares",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AudioVersions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                Sections = table.Column<string>(type: "jsonb", nullable: false),
                Confirmed = table.Column<bool>(type: "boolean", nullable: false),
                AudioStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AudioVoice = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                AudioContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                AudioSentences = table.Column<int>(type: "integer", nullable: false),
                AudioBytes = table.Column<long>(type: "bigint", nullable: false),
                AudioError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedByEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AudioVersions", x => x.Id);
                table.ForeignKey(
                    name: "FK_AudioVersions_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AudioVersions_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ReportShares_AudioVersionId",
            table: "ReportShares",
            column: "AudioVersionId");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ReportShares_OneReport",
            table: "ReportShares",
            sql: "num_nonnulls(\"ScanReportId\", \"AuditReportId\", \"AudioVersionId\") = 1");

        migrationBuilder.CreateIndex(
            name: "IX_AudioVersions_CreatedById",
            table: "AudioVersions",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_AudioVersions_ProjectId_CreatedAt",
            table: "AudioVersions",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.AddForeignKey(
            name: "FK_ReportShares_AudioVersions_AudioVersionId",
            table: "ReportShares",
            column: "AudioVersionId",
            principalTable: "AudioVersions",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ReportShares_AudioVersions_AudioVersionId",
            table: "ReportShares");

        migrationBuilder.DropTable(
            name: "AudioVersions");

        migrationBuilder.DropIndex(
            name: "IX_ReportShares_AudioVersionId",
            table: "ReportShares");

        migrationBuilder.DropCheckConstraint(
            name: "CK_ReportShares_OneReport",
            table: "ReportShares");

        migrationBuilder.DropColumn(
            name: "AudioVersionId",
            table: "ReportShares");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ReportShares_OneReport",
            table: "ReportShares",
            sql: "(\"ScanReportId\" IS NULL) <> (\"AuditReportId\" IS NULL)");
    }
}
