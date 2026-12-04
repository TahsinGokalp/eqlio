using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204120544_AuditChecklist : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "AuditId",
            table: "Issues",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Criterion",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Impact",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PageUrl",
            table: "Issues",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Selector",
            table: "Issues",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Source",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Scan");

        migrationBuilder.AddColumn<string>(
            name: "Title",
            table: "Issues",
            type: "character varying(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LockedAt",
            table: "Audits",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "LockedBy",
            table: "Audits",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AuditEvidence",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                FilePath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ContentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                FileSize = table.Column<long>(type: "bigint", nullable: true),
                CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditEvidence", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditEvidence_AspNetUsers_CreatedBy",
                    column: x => x.CreatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditEvidence_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditResultChanges",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                NoteChanged = table.Column<bool>(type: "boolean", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditResultChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditResultChanges_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditResultChanges_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditResults",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Note = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditResults_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditResults_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Issues_AuditId",
            table: "Issues",
            column: "AuditId");

        migrationBuilder.CreateIndex(
            name: "IX_Issues_ProjectId_Source",
            table: "Issues",
            columns: new[] { "ProjectId", "Source" });

        migrationBuilder.CreateIndex(
            name: "IX_Audits_LockedBy",
            table: "Audits",
            column: "LockedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditEvidence_AuditId_Criterion",
            table: "AuditEvidence",
            columns: new[] { "AuditId", "Criterion" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditEvidence_CreatedBy",
            table: "AuditEvidence",
            column: "CreatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditResultChanges_AuditId_Criterion_ChangedAt",
            table: "AuditResultChanges",
            columns: new[] { "AuditId", "Criterion", "ChangedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditResultChanges_UserId",
            table: "AuditResultChanges",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditResults_AuditId_Criterion_PageUrl",
            table: "AuditResults",
            columns: new[] { "AuditId", "Criterion", "PageUrl" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "IX_AuditResults_UpdatedBy",
            table: "AuditResults",
            column: "UpdatedBy");

        migrationBuilder.AddForeignKey(
            name: "FK_Audits_AspNetUsers_LockedBy",
            table: "Audits",
            column: "LockedBy",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_Issues_Audits_AuditId",
            table: "Issues",
            column: "AuditId",
            principalTable: "Audits",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Audits_AspNetUsers_LockedBy",
            table: "Audits");

        migrationBuilder.DropForeignKey(
            name: "FK_Issues_Audits_AuditId",
            table: "Issues");

        migrationBuilder.DropTable(
            name: "AuditEvidence");

        migrationBuilder.DropTable(
            name: "AuditResultChanges");

        migrationBuilder.DropTable(
            name: "AuditResults");

        migrationBuilder.DropIndex(
            name: "IX_Issues_AuditId",
            table: "Issues");

        migrationBuilder.DropIndex(
            name: "IX_Issues_ProjectId_Source",
            table: "Issues");

        migrationBuilder.DropIndex(
            name: "IX_Audits_LockedBy",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "AuditId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Criterion",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Impact",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "PageUrl",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Selector",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Source",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Title",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "LockedAt",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "LockedBy",
            table: "Audits");
    }
}
