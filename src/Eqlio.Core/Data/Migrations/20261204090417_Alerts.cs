using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204090417_Alerts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "AlertedAt",
            table: "Scans",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Alerts",
            table: "Projects",
            type: "jsonb",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "MailSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Host = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                Port = table.Column<int>(type: "integer", nullable: false),
                Security = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                UserName = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                PasswordCipher = table.Column<string>(type: "text", nullable: true),
                FromAddress = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                FromName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MailSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Webhooks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                SecretCipher = table.Column<string>(type: "text", nullable: false),
                Events = table.Column<int>(type: "integer", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Webhooks", x => x.Id);
                table.ForeignKey(
                    name: "FK_Webhooks_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WebhookDeliveries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WebhookId = table.Column<Guid>(type: "uuid", nullable: false),
                Event = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: true),
                Payload = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                ResponseStatus = table.Column<int>(type: "integer", nullable: true),
                Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WebhookDeliveries", x => x.Id);
                table.ForeignKey(
                    name: "FK_WebhookDeliveries_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_WebhookDeliveries_Webhooks_WebhookId",
                    column: x => x.WebhookId,
                    principalTable: "Webhooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WebhookDeliveries_ScanId",
            table: "WebhookDeliveries",
            column: "ScanId");

        migrationBuilder.CreateIndex(
            name: "IX_WebhookDeliveries_WebhookId_CreatedAt",
            table: "WebhookDeliveries",
            columns: new[] { "WebhookId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Webhooks_ProjectId",
            table: "Webhooks",
            column: "ProjectId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MailSettings");

        migrationBuilder.DropTable(
            name: "WebhookDeliveries");

        migrationBuilder.DropTable(
            name: "Webhooks");

        migrationBuilder.DropColumn(
            name: "AlertedAt",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Alerts",
            table: "Projects");
    }
}
