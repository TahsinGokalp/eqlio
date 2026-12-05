using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205033316_DataRetention : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Archive",
            table: "Scans",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ArchivedCheckedPages",
            table: "Scans",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PrunedAt",
            table: "Scans",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Retention",
            table: "Projects",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Retention",
            table: "OrganizationSettings",
            type: "jsonb",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.CreateTable(
            name: "CleanupRecords",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Scans = table.Column<int>(type: "integer", nullable: false),
                Pages = table.Column<int>(type: "integer", nullable: false),
                Findings = table.Column<int>(type: "integer", nullable: false),
                Reports = table.Column<int>(type: "integer", nullable: false),
                Files = table.Column<int>(type: "integer", nullable: false),
                Bytes = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CleanupRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_CleanupRecords_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_CleanupRecords_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CleanupRecords_At",
            table: "CleanupRecords",
            column: "At");

        migrationBuilder.CreateIndex(
            name: "IX_CleanupRecords_ProjectId",
            table: "CleanupRecords",
            column: "ProjectId");

        migrationBuilder.CreateIndex(
            name: "IX_CleanupRecords_UserId",
            table: "CleanupRecords",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CleanupRecords");

        migrationBuilder.DropColumn(
            name: "Archive",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "ArchivedCheckedPages",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "PrunedAt",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Retention",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "Retention",
            table: "OrganizationSettings");
    }
}
