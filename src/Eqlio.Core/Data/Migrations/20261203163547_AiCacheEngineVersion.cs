using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203163547_AiCacheEngineVersion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AiFixes_RuleId_ElementSignature_Language_ProviderId_Model_P~",
            table: "AiFixes");

        migrationBuilder.DropIndex(
            name: "IX_AiExplanations_RuleId_ElementSignature_Language_ProviderId_~",
            table: "AiExplanations");

        migrationBuilder.AddColumn<string>(
            name: "EngineVersion",
            table: "AiFixes",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "EngineVersion",
            table: "AiExplanations",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateIndex(
            name: "IX_AiFixes_RuleId_ElementSignature_Language_ProviderId_Model_P~",
            table: "AiFixes",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion", "EngineVersion" });

        migrationBuilder.CreateIndex(
            name: "IX_AiExplanations_RuleId_ElementSignature_Language_ProviderId_~",
            table: "AiExplanations",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion", "EngineVersion" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_AiFixes_RuleId_ElementSignature_Language_ProviderId_Model_P~",
            table: "AiFixes");

        migrationBuilder.DropIndex(
            name: "IX_AiExplanations_RuleId_ElementSignature_Language_ProviderId_~",
            table: "AiExplanations");

        migrationBuilder.DropColumn(
            name: "EngineVersion",
            table: "AiFixes");

        migrationBuilder.DropColumn(
            name: "EngineVersion",
            table: "AiExplanations");

        migrationBuilder.CreateIndex(
            name: "IX_AiFixes_RuleId_ElementSignature_Language_ProviderId_Model_P~",
            table: "AiFixes",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion" });

        migrationBuilder.CreateIndex(
            name: "IX_AiExplanations_RuleId_ElementSignature_Language_ProviderId_~",
            table: "AiExplanations",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion" },
            unique: true);
    }
}
