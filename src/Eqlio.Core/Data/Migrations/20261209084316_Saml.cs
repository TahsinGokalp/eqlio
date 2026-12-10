using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209084316_Saml : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SamlAssertionUses",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SamlAssertionUses", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SamlSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                MetadataUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                MetadataXml = table.Column<string>(type: "text", nullable: false),
                MetadataReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                IdpEntityId = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                EmailAttribute = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                NameAttribute = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                RoleAttribute = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                TrustEmail = table.Column<bool>(type: "boolean", nullable: false),
                SignUp = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AllowedDomains = table.Column<string>(type: "jsonb", nullable: false),
                RoleMappings = table.Column<string>(type: "jsonb", nullable: false),
                LocalSignInDisabled = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SamlSettings", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SamlAssertionUses_ExpiresAt",
            table: "SamlAssertionUses",
            column: "ExpiresAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SamlAssertionUses");

        migrationBuilder.DropTable(
            name: "SamlSettings");
    }
}
