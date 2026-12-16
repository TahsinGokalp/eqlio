using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261216134435_ContentPages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ContentPages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Slug = table.Column<string>(type: "character varying(26)", maxLength: 26, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                AudioVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                SignLanguageVideoId = table.Column<Guid>(type: "uuid", nullable: true),
                EasyReadText = table.Column<string>(type: "character varying(50000)", maxLength: 50000, nullable: true),
                FullText = table.Column<string>(type: "character varying(200000)", maxLength: 200000, nullable: true),
                LargePrint = table.Column<bool>(type: "boolean", nullable: false),
                Indexable = table.Column<bool>(type: "boolean", nullable: false),
                OpenCount = table.Column<long>(type: "bigint", nullable: false),
                CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedByEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContentPages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContentPages_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ContentPages_AudioVersions_AudioVersionId",
                    column: x => x.AudioVersionId,
                    principalTable: "AudioVersions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ContentPages_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ContentPages_SignLanguageVideos_SignLanguageVideoId",
                    column: x => x.SignLanguageVideoId,
                    principalTable: "SignLanguageVideos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ContentPages_AudioVersionId",
            table: "ContentPages",
            column: "AudioVersionId");

        migrationBuilder.CreateIndex(
            name: "IX_ContentPages_CreatedById",
            table: "ContentPages",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_ContentPages_ProjectId_CreatedAt",
            table: "ContentPages",
            columns: new[] { "ProjectId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ContentPages_SignLanguageVideoId",
            table: "ContentPages",
            column: "SignLanguageVideoId");

        migrationBuilder.CreateIndex(
            name: "IX_ContentPages_Slug",
            table: "ContentPages",
            column: "Slug",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ContentPages");
    }
}
