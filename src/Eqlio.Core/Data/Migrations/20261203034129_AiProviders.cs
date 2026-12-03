using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203034129_AiProviders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiProviders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                BaseUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                ApiKeyCipher = table.Column<string>(type: "text", nullable: true),
                TimeoutSeconds = table.Column<int>(type: "integer", nullable: false),
                MaxRetries = table.Column<int>(type: "integer", nullable: false),
                MaxConcurrency = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiProviders", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AiTaskModels",
            columns: table => new
            {
                Task = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiTaskModels", x => x.Task);
                table.ForeignKey(
                    name: "FK_AiTaskModels_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AiUsages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: true),
                ProviderName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Task = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                DurationMs = table.Column<int>(type: "integer", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                Succeeded = table.Column<bool>(type: "boolean", nullable: false),
                InputTokens = table.Column<int>(type: "integer", nullable: true),
                OutputTokens = table.Column<int>(type: "integer", nullable: true),
                Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiUsages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiUsages_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiProviders_Name",
            table: "AiProviders",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AiTaskModels_ProviderId",
            table: "AiTaskModels",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AiUsages_ProviderId",
            table: "AiUsages",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AiUsages_StartedAt",
            table: "AiUsages",
            column: "StartedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiTaskModels");

        migrationBuilder.DropTable(
            name: "AiUsages");

        migrationBuilder.DropTable(
            name: "AiProviders");
    }
}
