using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203011806_IssueGrouping : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Fingerprint",
            table: "ScanIssues",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "IssueId",
            table: "ScanIssues",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Issues",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Signature = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                RuleId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                FirstSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastScanId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Issues", x => x.Id);
                table.ForeignKey(
                    name: "FK_Issues_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Issues_Scans_LastScanId",
                    column: x => x.LastScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanIssues_IssueId",
            table: "ScanIssues",
            column: "IssueId");

        migrationBuilder.CreateIndex(
            name: "IX_Issues_LastScanId",
            table: "Issues",
            column: "LastScanId");

        migrationBuilder.CreateIndex(
            name: "IX_Issues_ProjectId_Fingerprint",
            table: "Issues",
            columns: new[] { "ProjectId", "Fingerprint" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_ScanIssues_Issues_IssueId",
            table: "ScanIssues",
            column: "IssueId",
            principalTable: "Issues",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ScanIssues_Issues_IssueId",
            table: "ScanIssues");

        migrationBuilder.DropTable(
            name: "Issues");

        migrationBuilder.DropIndex(
            name: "IX_ScanIssues_IssueId",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "Fingerprint",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "IssueId",
            table: "ScanIssues");
    }
}
