using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204113016_Audits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Audits",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                WcagVersion = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                WcagLevel = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                Auditor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                SampleScanId = table.Column<Guid>(type: "uuid", nullable: true),
                SampleSeed = table.Column<int>(type: "integer", nullable: true),
                SampleRandomCount = table.Column<int>(type: "integer", nullable: true),
                SampleFrozenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                SampleFrozenBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Audits", x => x.Id);
                table.ForeignKey(
                    name: "FK_Audits_AspNetUsers_SampleFrozenBy",
                    column: x => x.SampleFrozenBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Audits_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Audits_Scans_SampleScanId",
                    column: x => x.SampleScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "AuditSampleChanges",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                PageType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Reason = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditSampleChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditSampleChanges_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditSampleChanges_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditSamplePages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                PageType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Reason = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditSamplePages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditSamplePages_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Audits_ProjectId_CreatedAt",
            table: "Audits",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Audits_SampleFrozenBy",
            table: "Audits",
            column: "SampleFrozenBy");

        migrationBuilder.CreateIndex(
            name: "IX_Audits_SampleScanId",
            table: "Audits",
            column: "SampleScanId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditSampleChanges_AuditId_ChangedAt",
            table: "AuditSampleChanges",
            columns: new[] { "AuditId", "ChangedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditSampleChanges_UserId",
            table: "AuditSampleChanges",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditSamplePages_AuditId_Url",
            table: "AuditSamplePages",
            columns: new[] { "AuditId", "Url" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditSampleChanges");

        migrationBuilder.DropTable(
            name: "AuditSamplePages");

        migrationBuilder.DropTable(
            name: "Audits");
    }
}
