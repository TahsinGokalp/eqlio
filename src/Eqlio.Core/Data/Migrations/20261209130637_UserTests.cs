using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209130637_UserTests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "TestSessionId",
            table: "Issues",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "TestTaskId",
            table: "Issues",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "NameTesters",
            table: "AuditReports",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "AuditTestSessions",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AuditId = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Tester = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Participant = table.Column<bool>(type: "boolean", nullable: false),
                DisabilityCategory = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                Consent = table.Column<bool>(type: "boolean", nullable: false),
                AssistiveTechnology = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AssistiveTechnologyName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                AssistiveTechnologyVersion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Browser = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                OperatingSystem = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Device = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Observations = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditTestSessions", x => x.Id);
                table.CheckConstraint("CK_AuditTestSessions_Consent", "\"DisabilityCategory\" IS NULL OR \"Consent\"");
                table.ForeignKey(
                    name: "FK_AuditTestSessions_AspNetUsers_CreatedBy",
                    column: x => x.CreatedBy,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AuditTestSessions_Audits_AuditId",
                    column: x => x.AuditId,
                    principalTable: "Audits",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditTestFiles",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SessionId = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                FilePath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                ContentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditTestFiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditTestFiles_AuditTestSessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "AuditTestSessions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditTestTasks",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SessionId = table.Column<long>(type: "bigint", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                Observation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditTestTasks", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditTestTasks_AuditTestSessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "AuditTestSessions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Issues_TestSessionId",
            table: "Issues",
            column: "TestSessionId");

        migrationBuilder.CreateIndex(
            name: "IX_Issues_TestTaskId",
            table: "Issues",
            column: "TestTaskId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditTestFiles_SessionId",
            table: "AuditTestFiles",
            column: "SessionId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditTestSessions_AuditId_Date",
            table: "AuditTestSessions",
            columns: new[] { "AuditId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditTestSessions_CreatedBy",
            table: "AuditTestSessions",
            column: "CreatedBy");

        migrationBuilder.CreateIndex(
            name: "IX_AuditTestTasks_SessionId_Position",
            table: "AuditTestTasks",
            columns: new[] { "SessionId", "Position" });

        migrationBuilder.AddForeignKey(
            name: "FK_Issues_AuditTestSessions_TestSessionId",
            table: "Issues",
            column: "TestSessionId",
            principalTable: "AuditTestSessions",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_Issues_AuditTestTasks_TestTaskId",
            table: "Issues",
            column: "TestTaskId",
            principalTable: "AuditTestTasks",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Issues_AuditTestSessions_TestSessionId",
            table: "Issues");

        migrationBuilder.DropForeignKey(
            name: "FK_Issues_AuditTestTasks_TestTaskId",
            table: "Issues");

        migrationBuilder.DropTable(
            name: "AuditTestFiles");

        migrationBuilder.DropTable(
            name: "AuditTestTasks");

        migrationBuilder.DropTable(
            name: "AuditTestSessions");

        migrationBuilder.DropIndex(
            name: "IX_Issues_TestSessionId",
            table: "Issues");

        migrationBuilder.DropIndex(
            name: "IX_Issues_TestTaskId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "TestSessionId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "TestTaskId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "NameTesters",
            table: "AuditReports");
    }
}
