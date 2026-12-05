using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205082802_ScanSummaries : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IncludeSummary",
            table: "ScanReports",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "ScanSummaries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Text = table.Column<string>(type: "character varying(6000)", maxLength: 6000, nullable: false),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: true),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PromptVersion = table.Column<int>(type: "integer", nullable: false),
                Facts = table.Column<string>(type: "jsonb", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                RequestedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanSummaries", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanSummaries_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ScanSummaries_AspNetUsers_RequestedById",
                    column: x => x.RequestedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ScanSummaries_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanSummaries_ProviderId",
            table: "ScanSummaries",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanSummaries_RequestedById",
            table: "ScanSummaries",
            column: "RequestedById");

        migrationBuilder.CreateIndex(
            name: "IX_ScanSummaries_ScanId_Language",
            table: "ScanSummaries",
            columns: new[] { "ScanId", "Language" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ScanSummaries");

        migrationBuilder.DropColumn(
            name: "IncludeSummary",
            table: "ScanReports");
    }
}
