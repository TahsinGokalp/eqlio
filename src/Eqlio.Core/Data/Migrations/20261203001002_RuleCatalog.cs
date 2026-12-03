using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203001002_RuleCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "EngineRuleId",
            table: "ScanIssues",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Kind",
            table: "ScanIssues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            // Issues stored so far are all failures.
            defaultValue: "Violation");

        migrationBuilder.CreateTable(
            name: "RuleCatalogs",
            columns: table => new
            {
                EngineVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RuleCatalogs", x => x.EngineVersion);
            });

        migrationBuilder.CreateTable(
            name: "EngineRules",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EngineVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                RuleId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Impact = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                BestPractice = table.Column<bool>(type: "boolean", nullable: false),
                EnabledByDefault = table.Column<bool>(type: "boolean", nullable: false),
                Experimental = table.Column<bool>(type: "boolean", nullable: false),
                Deprecated = table.Column<bool>(type: "boolean", nullable: false),
                Help = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                HelpUrl = table.Column<string>(type: "text", nullable: true),
                Tags = table.Column<string[]>(type: "text[]", nullable: false),
                Criteria = table.Column<string[]>(type: "text[]", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngineRules", x => x.Id);
                table.ForeignKey(
                    name: "FK_EngineRules_RuleCatalogs_EngineVersion",
                    column: x => x.EngineVersion,
                    principalTable: "RuleCatalogs",
                    principalColumn: "EngineVersion",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanIssues_EngineRuleId",
            table: "ScanIssues",
            column: "EngineRuleId");

        migrationBuilder.CreateIndex(
            name: "IX_EngineRules_EngineVersion_RuleId",
            table: "EngineRules",
            columns: new[] { "EngineVersion", "RuleId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_ScanIssues_EngineRules_EngineRuleId",
            table: "ScanIssues",
            column: "EngineRuleId",
            principalTable: "EngineRules",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ScanIssues_EngineRules_EngineRuleId",
            table: "ScanIssues");

        migrationBuilder.DropTable(
            name: "EngineRules");

        migrationBuilder.DropTable(
            name: "RuleCatalogs");

        migrationBuilder.DropIndex(
            name: "IX_ScanIssues_EngineRuleId",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "EngineRuleId",
            table: "ScanIssues");

        migrationBuilder.DropColumn(
            name: "Kind",
            table: "ScanIssues");
    }
}
