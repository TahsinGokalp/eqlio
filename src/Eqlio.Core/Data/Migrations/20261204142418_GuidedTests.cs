using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204142418_GuidedTests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditGuidedAnswers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Test = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Step = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Item = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Answer = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditGuidedAnswers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditGuidedAnswers_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditGuidedAnswers_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ScanPageInventories",
            columns: table => new
            {
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Data = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanPageInventories", x => x.PageId);
                table.ForeignKey(
                    name: "FK_ScanPageInventories_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditGuidedAnswers_AuditId_Test_Step",
            table: "AuditGuidedAnswers",
            columns: new[] { "AuditId", "Test", "Step" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditGuidedAnswers_UpdatedBy",
            table: "AuditGuidedAnswers",
            column: "UpdatedBy");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditGuidedAnswers");

        migrationBuilder.DropTable(
            name: "ScanPageInventories");
    }
}
