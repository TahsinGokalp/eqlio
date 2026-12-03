using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261203023329_IssueReview : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Review",
            table: "IssueStatusChanges",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "ReviewChanged",
            table: "IssueStatusChanges",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "Review",
            table: "Issues",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Review",
            table: "IssueStatusChanges");

        migrationBuilder.DropColumn(
            name: "ReviewChanged",
            table: "IssueStatusChanges");

        migrationBuilder.DropColumn(
            name: "Review",
            table: "Issues");
    }
}
