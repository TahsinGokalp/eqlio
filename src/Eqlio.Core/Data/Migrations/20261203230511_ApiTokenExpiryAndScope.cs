using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203230511_ApiTokenExpiryAndScope : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ExpiresAt",
            table: "ApiTokens",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Scope",
            table: "ApiTokens",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            // Tokens created before scopes existed keep the full access they had.
            defaultValue: "ReadWrite");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ExpiresAt",
            table: "ApiTokens");

        migrationBuilder.DropColumn(
            name: "Scope",
            table: "ApiTokens");
    }
}
