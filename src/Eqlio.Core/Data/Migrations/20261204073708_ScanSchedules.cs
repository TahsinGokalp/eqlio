using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261204073708_ScanSchedules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Trigger",
            table: "Scans",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            // Scans from before schedules were all started by someone.
            defaultValue: "Manual");

        migrationBuilder.AddColumn<string>(
            name: "Schedule",
            table: "Projects",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ScheduleLastOutcome",
            table: "Projects",
            type: "character varying(16)",
            maxLength: 16,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ScheduleLastRunAt",
            table: "Projects",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ScheduleLastScanId",
            table: "Projects",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Trigger",
            table: "Scans");

        migrationBuilder.DropColumn(
            name: "Schedule",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "ScheduleLastOutcome",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "ScheduleLastRunAt",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "ScheduleLastScanId",
            table: "Projects");
    }
}
