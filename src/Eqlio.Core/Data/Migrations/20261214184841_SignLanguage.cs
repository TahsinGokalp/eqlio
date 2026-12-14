using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261214184841_SignLanguage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SignLanguageVideos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Language = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                Interpreter = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Transcript = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                FilePath = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                DurationSeconds = table.Column<double>(type: "double precision", nullable: true),
                Renditions = table.Column<string>(type: "jsonb", nullable: false),
                RenditionStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SignLanguageVideos", x => x.Id);
                table.ForeignKey(
                    name: "FK_SignLanguageVideos_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SignLanguageBindings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Selector = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                Heading = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SignLanguageBindings", x => x.Id);
                table.ForeignKey(
                    name: "FK_SignLanguageBindings_SignLanguageVideos_VideoId",
                    column: x => x.VideoId,
                    principalTable: "SignLanguageVideos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SignLanguageBindings_VideoId",
            table: "SignLanguageBindings",
            column: "VideoId");

        migrationBuilder.CreateIndex(
            name: "IX_SignLanguageVideos_ProjectId_CreatedAt",
            table: "SignLanguageVideos",
            columns: new[] { "ProjectId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SignLanguageBindings");

        migrationBuilder.DropTable(
            name: "SignLanguageVideos");
    }
}
