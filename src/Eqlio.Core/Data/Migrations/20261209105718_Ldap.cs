using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261209105718_Ldap : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LdapSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                Host = table.Column<string>(type: "character varying(253)", maxLength: 253, nullable: false),
                Port = table.Column<int>(type: "integer", nullable: false),
                Security = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                VerifyCertificate = table.Column<bool>(type: "boolean", nullable: false),
                TrustedCertificate = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: true),
                BindDn = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                BindPasswordCipher = table.Column<string>(type: "text", nullable: true),
                SearchBase = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                UserFilter = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                EmailAttribute = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                NameAttribute = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                TrustEmail = table.Column<bool>(type: "boolean", nullable: false),
                GroupSource = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                GroupAttribute = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                GroupSearchBase = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                GroupFilter = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                SignUp = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AllowedDomains = table.Column<string>(type: "jsonb", nullable: false),
                RoleMappings = table.Column<string>(type: "jsonb", nullable: false),
                LocalSignInDisabled = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LdapSettings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LdapSettings");
    }
}
