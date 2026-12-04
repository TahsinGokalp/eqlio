using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204131558_TurkeyChecklist : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ChecklistVersion",
            table: "Audits",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Institution",
            table: "Audits",
            type: "character varying(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Platform",
            table: "Audits",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Web");

        migrationBuilder.AddColumn<string>(
            name: "Standard",
            table: "Audits",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Wcag");

        migrationBuilder.AddColumn<string>(
            name: "Kind",
            table: "AuditReports",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Results");

        migrationBuilder.CreateTable(
            name: "AuditChecklistAnswers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Question = table.Column<int>(type: "integer", nullable: false),
                Answer = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                Note = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Evidence = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditChecklistAnswers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditChecklistAnswers_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditChecklistAnswers_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditCommissionMembers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Unit = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                WebMobileUnit = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditCommissionMembers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditCommissionMembers_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditReviewTests",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Stage = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                PerformedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                DisabilityGroup = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                AssistiveTechnology = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Tools = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Result = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditReviewTests", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditReviewTests_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditChecklistAnswers_AuditId_Question",
            table: "AuditChecklistAnswers",
            columns: new[] { "AuditId", "Question" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuditChecklistAnswers_UpdatedBy",
            table: "AuditChecklistAnswers",
            column: "UpdatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditCommissionMembers_AuditId_Position",
            table: "AuditCommissionMembers",
            columns: new[] { "AuditId", "Position" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditReviewTests_AuditId_Date",
            table: "AuditReviewTests",
            columns: new[] { "AuditId", "Date" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditChecklistAnswers");

        migrationBuilder.DropTable(
            name: "AuditCommissionMembers");

        migrationBuilder.DropTable(
            name: "AuditReviewTests");

        migrationBuilder.DropColumn(
            name: "ChecklistVersion",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Institution",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Platform",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Standard",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Kind",
            table: "AuditReports");
    }
}
