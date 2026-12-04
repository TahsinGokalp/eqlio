using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204154755_AccessibilityStatements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "StatementId",
            table: "AuditReports",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AccessibilityStatements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Template = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Content = table.Column<string>(type: "jsonb", nullable: false),
                FullConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FullConfirmedBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccessibilityStatements", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccessibilityStatements_AspNetUsers_FullConfirmedBy",
                    column: x => x.FullConfirmedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AccessibilityStatements_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AccessibilityStatements_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditReports_StatementId",
            table: "AuditReports",
            column: "StatementId");

        migrationBuilder.CreateIndex(
            name: "IX_AccessibilityStatements_AuditId_CreatedAt",
            table: "AccessibilityStatements",
            columns: new[] { "AuditId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AccessibilityStatements_FullConfirmedBy",
            table: "AccessibilityStatements",
            column: "FullConfirmedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AccessibilityStatements_UpdatedBy",
            table: "AccessibilityStatements",
            column: "UpdatedBy");

        migrationBuilder.AddForeignKey(
            name: "FK_AuditReports_AccessibilityStatements_StatementId",
            table: "AuditReports",
            column: "StatementId",
            principalTable: "AccessibilityStatements",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AuditReports_AccessibilityStatements_StatementId",
            table: "AuditReports");

        migrationBuilder.DropTable(
            name: "AccessibilityStatements");

        migrationBuilder.DropIndex(
            name: "IX_AuditReports_StatementId",
            table: "AuditReports");

        migrationBuilder.DropColumn(
            name: "StatementId",
            table: "AuditReports");
    }
}
