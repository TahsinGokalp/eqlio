using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205174601_ChatChannels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Kind",
            table: "Webhooks",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Webhook");

        migrationBuilder.AddColumn<string>(
            name: "UrlCipher",
            table: "Webhooks",
            type: "text",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Kind",
            table: "Webhooks");

        migrationBuilder.DropColumn(
            name: "UrlCipher",
            table: "Webhooks");
    }
}
