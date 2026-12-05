using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205194830_WeeklyDigest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Digest",
            table: "OrganizationSettings",
            type: "jsonb",
            nullable: false,
            defaultValue: "{\"Day\":\"monday\",\"Time\":\"08:00\",\"TimeZone\":\"UTC\"}");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DigestSentFor",
            table: "OrganizationSettings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<List<Guid>>(
            name: "DigestProjects",
            table: "AspNetUsers",
            type: "uuid[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.AddColumn<bool>(
            name: "DigestWhenQuiet",
            table: "AspNetUsers",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "WeeklyDigest",
            table: "AspNetUsers",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Digest",
            table: "OrganizationSettings");

        migrationBuilder.DropColumn(
            name: "DigestSentFor",
            table: "OrganizationSettings");

        migrationBuilder.DropColumn(
            name: "DigestProjects",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "DigestWhenQuiet",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "WeeklyDigest",
            table: "AspNetUsers");
    }
}
