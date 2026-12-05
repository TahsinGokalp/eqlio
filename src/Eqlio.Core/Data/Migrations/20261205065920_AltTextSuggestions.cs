using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205065920_AltTextSuggestions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AltTextSuggestions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Selector = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Source = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CurrentAlt = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Reason = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ImagePath = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Context = table.Column<string>(type: "jsonb", nullable: true),
                Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                NoteLanguage = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                SuggestedAlt = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                LongDescription = table.Column<string>(type: "character varying(4001)", maxLength: 4001, nullable: true),
                Note = table.Column<string>(type: "character varying(1001)", maxLength: 1001, nullable: true),
                ProviderId = table.Column<Guid>(type: "uuid", nullable: true),
                Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Review = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ApprovedAlt = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                ReviewedById = table.Column<Guid>(type: "uuid", nullable: true),
                ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RequestedById = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AltTextSuggestions", x => x.Id);
                table.ForeignKey(
                    name: "FK_AltTextSuggestions_AiProviders_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "AiProviders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AltTextSuggestions_AspNetUsers_RequestedById",
                    column: x => x.RequestedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AltTextSuggestions_AspNetUsers_ReviewedById",
                    column: x => x.ReviewedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_AltTextSuggestions_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AltTextSuggestions_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AltTextSuggestions_PageId",
            table: "AltTextSuggestions",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_AltTextSuggestions_ProviderId",
            table: "AltTextSuggestions",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_AltTextSuggestions_RequestedById",
            table: "AltTextSuggestions",
            column: "RequestedById");

        migrationBuilder.CreateIndex(
            name: "IX_AltTextSuggestions_ReviewedById",
            table: "AltTextSuggestions",
            column: "ReviewedById");

        migrationBuilder.CreateIndex(
            name: "IX_AltTextSuggestions_ScanId_PageId_Selector",
            table: "AltTextSuggestions",
            columns: new[] { "ScanId", "PageId", "Selector" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AltTextSuggestions");
    }
}
