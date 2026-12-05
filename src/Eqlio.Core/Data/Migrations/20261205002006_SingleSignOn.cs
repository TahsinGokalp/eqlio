using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205002006_SingleSignOn : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SingleSignOnSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                DiscoveryUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                ClientId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ClientSecretCipher = table.Column<string>(type: "text", nullable: true),
                Scopes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                SignUp = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AllowedDomains = table.Column<string>(type: "jsonb", nullable: false),
                RoleClaim = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                RoleMappings = table.Column<string>(type: "jsonb", nullable: false),
                LocalSignInDisabled = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SingleSignOnSettings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SingleSignOnSettings");
    }
}
