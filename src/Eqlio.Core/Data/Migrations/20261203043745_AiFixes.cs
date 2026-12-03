using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203043745_AiFixes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiFixes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RuleId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ElementSignature = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PromptVersion = table.Column<int>(type: "integer", nullable: false),
                OriginalHtml = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                FixedHtml = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                Rationale = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                ModelAsksForReview = table.Column<bool>(type: "boolean", nullable: false),
                Attempt = table.Column<int>(type: "integer", nullable: false),
                CheckStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CheckMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CheckEngineVersion = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiFixes", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiFixes_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiFixes_ProviderId",
            table: "AiFixes",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AiFixes_RuleId_ElementSignature_Language_ProviderId_Model_P~",
            table: "AiFixes",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiFixes");
    }
}
