using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203040751_AiExplanations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiExplanations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RuleId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ElementSignature = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PromptVersion = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiExplanations", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiExplanations_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiExplanations_ProviderId",
            table: "AiExplanations",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AiExplanations_RuleId_ElementSignature_Language_ProviderId_~",
            table: "AiExplanations",
            columns: new[] { "RuleId", "ElementSignature", "Language", "ProviderId", "Model", "PromptVersion" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiExplanations");
    }
}
