using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204164703_UserFlows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "FlowId",
            table: "Scans",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FlowName",
            table: "Scans",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FlowSteps",
            table: "Scans",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "State",
            table: "ScanPages",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "UserFlows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Steps = table.Column<string>(type: "jsonb", nullable: false),
                SecretNames = table.Column<string>(type: "jsonb", nullable: false),
                SecretsCipher = table.Column<string>(type: "text", nullable: true),
                SecretsOrigin = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserFlows", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserFlows_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Scans_FlowId",
            table: "Scans",
            column: "FlowId");

        migrationBuilder.CreateIndex(
            name: "IX_UserFlows_ProjectId_CreatedAt",
            table: "UserFlows",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_UserFlows_ProjectId_SignIn",
            table: "UserFlows",
            column: "ProjectId",
            unique: true,
            filter: "\"Kind\" = 'SignIn'");

        migrationBuilder.AddForeignKey(
            name: "FK_Scans_UserFlows_FlowId",
            table: "Scans",
            column: "FlowId",
            principalTable: "UserFlows",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Scans_UserFlows_FlowId",
            table: "Scans");

        migrationBuilder.DropTable(
            name: "UserFlows");

        migrationBuilder.DropIndex(
            name: "IX_Scans_FlowId",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "FlowId",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "FlowName",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "FlowSteps",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "State",
            table: "ScanPages");
    }
}
