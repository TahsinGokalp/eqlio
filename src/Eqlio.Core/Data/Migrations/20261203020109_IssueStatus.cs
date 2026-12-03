using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203020109_IssueStatus : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Note",
            table: "Issues",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ReopenedAt",
            table: "Issues",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Open");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "StatusChangedAt",
            table: "Issues",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "IssueStatusChanges",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                IssueId = table.Column<long>(type: "bigint", nullable: false),
                FromStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ToStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                NoteChanged = table.Column<bool>(type: "boolean", nullable: false),
                Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Cause = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                ScanId = table.Column<Guid>(type: "uuid", nullable: true),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IssueStatusChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_IssueStatusChanges_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_IssueStatusChanges_Issues_IssueId",
                    column: x => x.IssueId,
                    principalTable: "Issues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_IssueStatusChanges_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Issues_ProjectId_Status",
            table: "Issues",
            columns: new[] { "ProjectId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_IssueStatusChanges_IssueId_ChangedAt",
            table: "IssueStatusChanges",
            columns: new[] { "IssueId", "ChangedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_IssueStatusChanges_ScanId",
            table: "IssueStatusChanges",
            column: "ScanId");

        migrationBuilder.CreateIndex(
            name: "IX_IssueStatusChanges_UserId",
            table: "IssueStatusChanges",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IssueStatusChanges");

        migrationBuilder.DropIndex(
            name: "IX_Issues_ProjectId_Status",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Note",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "ReopenedAt",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "StatusChangedAt",
            table: "Issues");
    }
}
