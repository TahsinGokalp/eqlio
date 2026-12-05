using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205013248_IssueAssignmentAndComments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "AssignmentChanged",
            table: "IssueStatusChanges",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<Guid>(
            name: "FromAssigneeId",
            table: "IssueStatusChanges",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ToAssigneeId",
            table: "IssueStatusChanges",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "AssigneeId",
            table: "Issues",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IssueNotifications",
            table: "AspNetUsers",
            type: "boolean",
            nullable: false,
            // Existing accounts get e-mails about issues, as new ones do.
            defaultValue: true);

        migrationBuilder.AddColumn<string>(
            name: "MailLanguage",
            table: "AspNetUsers",
            type: "character varying(8)",
            maxLength: 8,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "IssueComments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                IssueId = table.Column<long>(type: "bigint", nullable: false),
                AuthorId = table.Column<Guid>(type: "uuid", nullable: true),
                Body = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IssueComments", x => x.Id);
                table.ForeignKey(
                    name: "FK_IssueComments_AspNetUsers_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_IssueComments_Issues_IssueId",
                    column: x => x.IssueId,
                    principalTable: "Issues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_IssueStatusChanges_FromAssigneeId",
            table: "IssueStatusChanges",
            column: "FromAssigneeId");

        migrationBuilder.CreateIndex(
            name: "IX_IssueStatusChanges_ToAssigneeId",
            table: "IssueStatusChanges",
            column: "ToAssigneeId");

        migrationBuilder.CreateIndex(
            name: "IX_Issues_AssigneeId_Status",
            table: "Issues",
            columns: new[] { "AssigneeId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_IssueComments_AuthorId",
            table: "IssueComments",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_IssueComments_IssueId_CreatedAt",
            table: "IssueComments",
            columns: new[] { "IssueId", "CreatedAt" });

        migrationBuilder.AddForeignKey(
            name: "FK_Issues_AspNetUsers_AssigneeId",
            table: "Issues",
            column: "AssigneeId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_IssueStatusChanges_AspNetUsers_FromAssigneeId",
            table: "IssueStatusChanges",
            column: "FromAssigneeId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_IssueStatusChanges_AspNetUsers_ToAssigneeId",
            table: "IssueStatusChanges",
            column: "ToAssigneeId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Issues_AspNetUsers_AssigneeId",
            table: "Issues");

        migrationBuilder.DropForeignKey(
            name: "FK_IssueStatusChanges_AspNetUsers_FromAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropForeignKey(
            name: "FK_IssueStatusChanges_AspNetUsers_ToAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropTable(
            name: "IssueComments");

        migrationBuilder.DropIndex(
            name: "IX_IssueStatusChanges_FromAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropIndex(
            name: "IX_IssueStatusChanges_ToAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropIndex(
            name: "IX_Issues_AssigneeId_Status",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "AssignmentChanged",
            table: "IssueStatusChanges");

        migrationBuilder.DropColumn(
            name: "FromAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropColumn(
            name: "ToAssigneeId",
            table: "IssueStatusChanges");

        migrationBuilder.DropColumn(
            name: "AssigneeId",
            table: "Issues");

        migrationBuilder.DropColumn(
            name: "IssueNotifications",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "MailLanguage",
            table: "AspNetUsers");
    }
}
