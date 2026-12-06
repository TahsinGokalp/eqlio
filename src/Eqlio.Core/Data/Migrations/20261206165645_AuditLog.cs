using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261206165645_AuditLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ActorTokenId",
            table: "SecurityEvents",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ActorTokenName",
            table: "SecurityEvents",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "After",
            table: "SecurityEvents",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Before",
            table: "SecurityEvents",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IpAddress",
            table: "SecurityEvents",
            type: "character varying(45)",
            maxLength: 45,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecordId",
            table: "SecurityEvents",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RecordType",
            table: "SecurityEvents",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "AuditLog",
            table: "OrganizationSettings",
            type: "jsonb",
            nullable: false,
            defaultValue: "{\"KeepDays\":365,\"StoreIpAddresses\":true}");

        migrationBuilder.CreateIndex(
            name: "IX_SecurityEvents_Kind",
            table: "SecurityEvents",
            column: "Kind");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_SecurityEvents_Kind",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "ActorTokenId",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "ActorTokenName",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "After",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "Before",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "IpAddress",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "RecordId",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "RecordType",
            table: "SecurityEvents");

        migrationBuilder.DropColumn(
            name: "AuditLog",
            table: "OrganizationSettings");
    }
}
