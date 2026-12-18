using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209143347_AuditWorkspace : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PreviousAuditId",
            table: "Audits",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "RequireSecondReview",
            table: "Audits",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "Round",
            table: "Audits",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "Version",
            table: "AuditResults",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Step",
            table: "AuditEvidence",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AuditAssignments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignedBy = table.Column<Guid>(type: "uuid", nullable: true),
                AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditAssignments", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditAssignments_AspNetUsers_AssignedBy",
                    column: x => x.AssignedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditAssignments_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AuditAssignments_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditCriterionReviews",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ReviewedBy = table.Column<Guid>(type: "uuid", nullable: true),
                ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditCriterionReviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditCriterionReviews_AspNetUsers_ReviewedBy",
                    column: x => x.ReviewedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditCriterionReviews_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditFindings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AffectedUsers = table.Column<string>(type: "jsonb", nullable: false),
                StepsToReproduce = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Recommendation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Pages = table.Column<string>(type: "jsonb", nullable: false),
                PreviousId = table.Column<long>(type: "bigint", nullable: true),
                Retest = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditFindings", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditFindings_AspNetUsers_CreatedBy",
                    column: x => x.CreatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditFindings_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditFindings_AuditFindings_PreviousId",
                    column: x => x.PreviousId,
                    principalTable: "AuditFindings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditFindings_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditStepResults",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Criterion = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                PageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Step = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Note = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false),
                UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditStepResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditStepResults_AspNetUsers_UpdatedBy",
                    column: x => x.UpdatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditStepResults_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditTemplates",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Standard = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                WcagVersion = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                WcagLevel = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                ChecklistVersion = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                Platform = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                RandomCount = table.Column<int>(type: "integer", nullable: true),
                RequireSecondReview = table.Column<bool>(type: "boolean", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditTemplates", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditTemplates_AspNetUsers_CreatedBy",
                    column: x => x.CreatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Audits_PreviousAuditId",
            table: "Audits",
            column: "PreviousAuditId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditAssignments_AssignedBy",
            table: "AuditAssignments",
            column: "AssignedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditAssignments_AuditId_Criterion_PageUrl",
            table: "AuditAssignments",
            columns: new[] { "AuditId", "Criterion", "PageUrl" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "IX_AuditAssignments_UserId",
            table: "AuditAssignments",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditCriterionReviews_AuditId_Criterion",
            table: "AuditCriterionReviews",
            columns: new[] { "AuditId", "Criterion" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuditCriterionReviews_ReviewedBy",
            table: "AuditCriterionReviews",
            column: "ReviewedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditFindings_AuditId_Criterion",
            table: "AuditFindings",
            columns: new[] { "AuditId", "Criterion" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditFindings_CreatedBy",
            table: "AuditFindings",
            column: "CreatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditFindings_PreviousId",
            table: "AuditFindings",
            column: "PreviousId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditFindings_UpdatedBy",
            table: "AuditFindings",
            column: "UpdatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditStepResults_AuditId_Criterion_PageUrl_Step",
            table: "AuditStepResults",
            columns: new[] { "AuditId", "Criterion", "PageUrl", "Step" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "IX_AuditStepResults_UpdatedBy",
            table: "AuditStepResults",
            column: "UpdatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditTemplates_CreatedBy",
            table: "AuditTemplates",
            column: "CreatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditTemplates_Name",
            table: "AuditTemplates",
            column: "Name",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Audits_Audits_PreviousAuditId",
            table: "Audits",
            column: "PreviousAuditId",
            principalTable: "Audits",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Audits_Audits_PreviousAuditId",
            table: "Audits");

        migrationBuilder.DropTable(
            name: "AuditAssignments");

        migrationBuilder.DropTable(
            name: "AuditCriterionReviews");

        migrationBuilder.DropTable(
            name: "AuditFindings");

        migrationBuilder.DropTable(
            name: "AuditStepResults");

        migrationBuilder.DropTable(
            name: "AuditTemplates");

        migrationBuilder.DropIndex(
            name: "IX_Audits_PreviousAuditId",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "PreviousAuditId",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "RequireSecondReview",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Round",
            table: "Audits");

        migrationBuilder.DropColumn(
            name: "Version",
            table: "AuditResults");

        migrationBuilder.DropColumn(
            name: "Step",
            table: "AuditEvidence");
    }
}
