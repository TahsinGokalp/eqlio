using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209221409_Assistant : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Assistant",
            table: "OrganizationSettings",
            type: "jsonb",
            nullable: false,
            defaultValue: "{\"KeepDays\":90,\"DailyRequestsPerUser\":null}");

        migrationBuilder.AddColumn<Guid>(
            name: "UserId",
            table: "AiUsages",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AssistantConversations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantConversations", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantConversations_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AssistantConversations_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AssistantMessages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Text = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Tools = table.Column<string[]>(type: "text[]", nullable: false),
                Links = table.Column<string[]>(type: "text[]", nullable: false),
                UnverifiedNumbers = table.Column<string[]>(type: "text[]", nullable: false),
                ConformanceClaims = table.Column<string[]>(type: "text[]", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantMessages_AssistantConversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "AssistantConversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsages_UserId_Task_StartedAt",
            table: "AiUsages",
            columns: new[] { "UserId", "Task", "StartedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantConversations_ProjectId_UserId_UpdatedAt",
            table: "AssistantConversations",
            columns: new[] { "ProjectId", "UserId", "UpdatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantConversations_UpdatedAt",
            table: "AssistantConversations",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantConversations_UserId",
            table: "AssistantConversations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantMessages_ConversationId_Id",
            table: "AssistantMessages",
            columns: new[] { "ConversationId", "Id" });

        migrationBuilder.AddForeignKey(
            name: "FK_AiUsages_AspNetUsers_UserId",
            table: "AiUsages",
            column: "UserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AiUsages_AspNetUsers_UserId",
            table: "AiUsages");

        migrationBuilder.DropTable(
            name: "AssistantMessages");

        migrationBuilder.DropTable(
            name: "AssistantConversations");

        migrationBuilder.DropIndex(
            name: "IX_AiUsages_UserId_Task_StartedAt",
            table: "AiUsages");

        migrationBuilder.DropColumn(
            name: "Assistant",
            table: "OrganizationSettings");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "AiUsages");
    }
}
