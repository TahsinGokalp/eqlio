using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204231222_UserRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DisabledAt",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "InvitationExpiresAt",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "InvitationHash",
            table: "AspNetUsers",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "InvitedBy",
            table: "AspNetUsers",
            type: "uuid",
            nullable: true);

        // Accounts that exist before roles keep every right they had: they become owners.
        migrationBuilder.AddColumn<string>(
            name: "Role",
            table: "AspNetUsers",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "Owner");

        migrationBuilder.CreateTable(
            name: "SecurityEvents",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Kind = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                ActorEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                TargetUserId = table.Column<Guid>(type: "uuid", nullable: true),
                TargetEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SecurityEvents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_InvitationHash",
            table: "AspNetUsers",
            column: "InvitationHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_SecurityEvents_At",
            table: "SecurityEvents",
            column: "At");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SecurityEvents");

        migrationBuilder.DropIndex(
            name: "IX_AspNetUsers_InvitationHash",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "DisabledAt",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "InvitationExpiresAt",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "InvitationHash",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "InvitedBy",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Role",
            table: "AspNetUsers");
    }
}
