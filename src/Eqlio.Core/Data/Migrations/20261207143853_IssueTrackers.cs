using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261207143853_IssueTrackers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "IssueTrackers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                BaseUrl = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                Target = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                TokenCipher = table.Column<string>(type: "text", nullable: false),
                IssueType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Labels = table.Column<string>(type: "jsonb", nullable: false),
                SeverityLabels = table.Column<bool>(type: "boolean", nullable: false),
                Assignees = table.Column<string>(type: "jsonb", nullable: false),
                OnFixed = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AutoOpenCritical = table.Column<bool>(type: "boolean", nullable: false),
                Enabled = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IssueTrackers", x => x.Id);
                table.ForeignKey(
                    name: "FK_IssueTrackers_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "IssueTrackerLinks",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                IssueId = table.Column<long>(type: "bigint", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                TrackerId = table.Column<Guid>(type: "uuid", nullable: true),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                IncludeScreenshot = table.Column<bool>(type: "boolean", nullable: false),
                Automatic = table.Column<bool>(type: "boolean", nullable: false),
                CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                ExternalId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Url = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                ExternalClosed = table.Column<bool>(type: "boolean", nullable: true),
                StateCheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FixStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                FixedSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IssueTrackerLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_IssueTrackerLinks_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_IssueTrackerLinks_IssueTrackers_TrackerId",
                    column: x => x.TrackerId,
                    principalTable: "IssueTrackers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_IssueTrackerLinks_Issues_IssueId",
                    column: x => x.IssueId,
                    principalTable: "Issues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_IssueTrackerLinks_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_IssueTrackerLinks_CreatedById",
            table: "IssueTrackerLinks",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_IssueTrackerLinks_IssueId",
            table: "IssueTrackerLinks",
            column: "IssueId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_IssueTrackerLinks_ProjectId_Status",
            table: "IssueTrackerLinks",
            columns: new[] { "ProjectId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_IssueTrackerLinks_TrackerId",
            table: "IssueTrackerLinks",
            column: "TrackerId");

        migrationBuilder.CreateIndex(
            name: "IX_IssueTrackers_ProjectId",
            table: "IssueTrackers",
            column: "ProjectId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IssueTrackerLinks");

        migrationBuilder.DropTable(
            name: "IssueTrackers");
    }
}
