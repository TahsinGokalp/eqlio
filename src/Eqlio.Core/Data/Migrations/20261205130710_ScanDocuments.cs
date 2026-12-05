using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261205130710_ScanDocuments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ScanDocuments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ScanId = table.Column<Guid>(type: "uuid", nullable: false),
                Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                Type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Problem = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                HttpStatus = table.Column<int>(type: "integer", nullable: true),
                ContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Size = table.Column<long>(type: "bigint", nullable: true),
                Tagged = table.Column<bool>(type: "boolean", nullable: true),
                HasTitle = table.Column<bool>(type: "boolean", nullable: true),
                HasLanguage = table.Column<bool>(type: "boolean", nullable: true),
                Language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: true),
                FoundAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanDocuments_Scans_ScanId",
                    column: x => x.ScanId,
                    principalTable: "Scans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ScanDocumentLinks",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                DocumentId = table.Column<long>(type: "bigint", nullable: false),
                PageId = table.Column<long>(type: "bigint", nullable: false),
                Text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanDocumentLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanDocumentLinks_ScanDocuments_DocumentId",
                    column: x => x.DocumentId,
                    principalTable: "ScanDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ScanDocumentLinks_ScanPages_PageId",
                    column: x => x.PageId,
                    principalTable: "ScanPages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ScanDocumentLinks_DocumentId_PageId",
            table: "ScanDocumentLinks",
            columns: new[] { "DocumentId", "PageId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ScanDocumentLinks_PageId",
            table: "ScanDocumentLinks",
            column: "PageId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanDocuments_ScanId_Url",
            table: "ScanDocuments",
            columns: new[] { "ScanId", "Url" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ScanDocumentLinks");

        migrationBuilder.DropTable(
            name: "ScanDocuments");
    }
}
