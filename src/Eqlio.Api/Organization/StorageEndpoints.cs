using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Organization;
using Eqlio.Core.Retention;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Organization;

/// <summary>Storage use, retention rules and the removal of scan data (see <c>docs/retention.md</c>).</summary>
public static class StorageEndpoints
{
    /// <summary>How many clean-up records the storage page lists.</summary>
    public const int RecordCount = 20;

    public static void MapStorageEndpoints(this RouteGroupBuilder api)
    {
        var storage = api.MapGroup("/storage").WithTags("Storage");
        storage.MapGet("/", Get).RequireRole(UserRole.Admin)
            .WithSummary("Storage use of each project, the retention rules and the latest clean-ups")
            .Produces<StorageDto>();
        storage.MapPut("/retention", UpdateRetention).RequireRole(UserRole.Admin)
            .WithSummary("Set how long scan results are kept for projects without a rule of their own; empty limits keep them for good")
            .Produces<RetentionDto>()
            .ProducesValidationProblem();
        storage.MapPost("/clean-up", CleanUp).RequireRole(UserRole.Admin)
            .WithSummary("Apply the retention rules now, as the nightly clean-up does")
            .Produces<CleanupCountsDto>();

        var projects = api.MapGroup("/projects").WithTags("Storage");
        projects.MapPut("/{id:guid}/retention", UpdateProjectRetention).RequireRole(UserRole.Admin)
            .WithSummary("Give a project its own retention rule, or let it follow the installation's")
            .Produces<ProjectRetentionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapDelete("/{id:guid}/scans", DeleteProjectScans).RequireRole(UserRole.Admin)
            .WithSummary("Delete every finished scan of a project with its results; issues and their history stay, and scans of a completed audit are kept")
            .Produces<CleanupCountsDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Get(EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var defaults = (await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken))?.Retention ?? new RetentionSettings();
        var projects = await db.Projects.AsNoTracking().OrderBy(project => project.Name).ToListAsync(cancellationToken);
        var scans = await db.Scans
            .AsNoTracking()
            .Select(scan => new { scan.Id, scan.ProjectId, Pruned = scan.PrunedAt != null })
            .ToListAsync(cancellationToken);
        var audits = await db.Audits.AsNoTracking().Select(audit => new { audit.Id, audit.ProjectId }).ToListAsync(cancellationToken);
        var databaseBytes = await db.Database
            .SqlQueryRaw<long>("""SELECT pg_database_size(current_database()) AS "Value" """)
            .FirstAsync(cancellationToken);
        var rowBytes = (await db.Database.SqlQueryRaw<ProjectBytes>(ProjectBytesSql).ToListAsync(cancellationToken))
            .ToDictionary(row => row.ProjectId, row => row.Bytes);

        var scansByProject = scans.ToLookup(scan => scan.ProjectId);
        var auditsByProject = audits.ToLookup(audit => audit.ProjectId, audit => audit.Id);
        var rows = projects.Select(project =>
        {
            var files = scansByProject[project.Id].Aggregate(FileUsage.None, (sum, scan) => sum + evidence.ScanUsage(scan.Id));
            files = auditsByProject[project.Id].Aggregate(files, (sum, audit) => sum + evidence.AuditUsage(audit));
            files += evidence.SignLanguageUsage(project.Id);
            files += evidence.AudioVersionUsage(project.Id);
            return new ProjectStorageDto(
                project.Id,
                project.Name,
                project.Retention is { } own ? RetentionDto.From(own) : null,
                scansByProject[project.Id].Count(),
                scansByProject[project.Id].Count(scan => scan.Pruned),
                rowBytes.GetValueOrDefault(project.Id),
                files.Files,
                files.Bytes);
        }).ToList();

        var total = evidence.TotalUsage();
        var records = await db.CleanupRecords
            .AsNoTracking()
            .OrderByDescending(record => record.At)
            .ThenByDescending(record => record.Id)
            .Take(RecordCount)
            .Select(record => new CleanupRecordDto(
                record.Id,
                record.Kind,
                record.At,
                record.ProjectId,
                db.Projects.Where(project => project.Id == record.ProjectId).Select(project => project.Name).FirstOrDefault(),
                record.Scans,
                record.Pages,
                record.Findings,
                record.Reports,
                record.Files,
                record.Bytes))
            .ToListAsync(cancellationToken);

        return Results.Ok(new StorageDto(RetentionDto.From(defaults), databaseBytes, total.Files, total.Bytes, rows, records));
    }

    private static async Task<IResult> UpdateRetention(
        RetentionRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (RetentionRules.Validate(request.KeepScans, request.KeepDays, errors) is not { } rule)
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        var changes = AuditChanges.Compare(new { settings.Retention }, new { Retention = rule });
        if (changes.After is not null)
        {
            db.Record(context, SecurityEventKind.RetentionChanged, "installation", recordType: "settings", recordId: "retention", changes: changes);
        }

        settings.Retention = rule;
        settings.UpdatedAt = time.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (db.Entry(settings).State == EntityState.Added)
        {
            // Another request created the row first; the last save wins.
            db.Entry(settings).State = EntityState.Detached;
            var existing = await db.OrganizationSettings.FirstAsync(cancellationToken);
            existing.Retention = rule;
            existing.UpdatedAt = time.GetUtcNow();
            db.Record(context, SecurityEventKind.RetentionChanged, "installation", recordType: "settings", recordId: "retention", changes: changes);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(RetentionDto.From(rule));
    }

    private static async Task<IResult> UpdateProjectRetention(
        Guid id, ProjectRetentionRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var rule = request.FollowInstallation ? null : RetentionRules.Validate(request.KeepScans, request.KeepDays, errors);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        Projects.ProjectEndpoints.RecordChange(context, db, project, "retention", new { project.Retention }, new { Retention = rule });
        project.Retention = rule;
        project.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ProjectRetentionDto(project.Id, rule is null ? null : RetentionDto.From(rule)));
    }

    private static async Task<IResult> CleanUp(
        HttpContext context, EqlioDbContext db, EvidenceStore evidence, TimeProvider time, CancellationToken cancellationToken)
    {
        var counts = await DataCleanup.ApplyRetentionAsync(db, evidence, time.GetUtcNow(), cancellationToken);
        db.ChangeTracker.Clear();
        db.Record(context, SecurityEventKind.ScanDataCleanedUp, recordType: "settings", recordId: "retention", changes: (CountsSnapshot(counts), null));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(CleanupCountsDto.From(counts));
    }

    private static async Task<IResult> DeleteProjectScans(
        Guid id, HttpContext context, EqlioDbContext db, EvidenceStore evidence, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var counts = await DataCleanup.DeleteProjectScansAsync(db, evidence, id, cancellationToken);
        if (counts.Scans > 0)
        {
            await DataCleanup.RecordAsync(db, CleanupKind.Project, id, context.User.UserId(), time.GetUtcNow(), counts, cancellationToken);
        }

        db.ChangeTracker.Clear();
        var name = await db.Projects.Where(project => project.Id == id).Select(project => project.Name).FirstOrDefaultAsync(cancellationToken);
        db.Record(context, SecurityEventKind.ProjectScansDeleted, name, projectId: id, recordType: "project", recordId: id.ToString(), changes: (CountsSnapshot(counts), null));
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(CleanupCountsDto.From(counts));
    }

    /// <summary>What a removal took, as the "before" of its audit log entry.</summary>
    private static string? CountsSnapshot(CleanupCounts counts) =>
        AuditChanges.Snapshot(new { counts.Scans, counts.Pages, counts.Findings, counts.Reports, counts.Files });

    /// <summary>
    /// The size of each project's rows: its scans with their pages, findings, page contents, keyboard walks, reports and
    /// changes, and its issues with their history and comments. Measured row by row, so indexes and the space a
    /// table has not given back yet are not included.
    /// </summary>
    private const string ProjectBytesSql = """
        SELECT p."Id" AS "ProjectId", (
            COALESCE((SELECT SUM(pg_column_size(s.*)) FROM "Scans" s WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanPages" x JOIN "Scans" s ON s."Id" = x."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanIssues" x JOIN "Scans" s ON s."Id" = x."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanPageInventories" x JOIN "ScanPages" g ON g."Id" = x."PageId" JOIN "Scans" s ON s."Id" = g."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanPageKeyboards" x JOIN "ScanPages" g ON g."Id" = x."PageId" JOIN "Scans" s ON s."Id" = g."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanReports" x JOIN "Scans" s ON s."Id" = x."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "ScanChanges" x JOIN "Scans" s ON s."Id" = x."ScanId" WHERE s."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(i.*)) FROM "Issues" i WHERE i."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "IssueStatusChanges" x JOIN "Issues" i ON i."Id" = x."IssueId" WHERE i."ProjectId" = p."Id"), 0)
          + COALESCE((SELECT SUM(pg_column_size(x.*)) FROM "IssueComments" x JOIN "Issues" i ON i."Id" = x."IssueId" WHERE i."ProjectId" = p."Id"), 0)
        )::bigint AS "Bytes"
        FROM "Projects" p
        """;

    private sealed record ProjectBytes(Guid ProjectId, long Bytes);
}

/// <param name="KeepScans">Results of this many latest finished scans of a project are kept; empty for no limit.</param>
/// <param name="KeepDays">Results of scans started in this many days are kept; empty for no limit.</param>
public record RetentionDto(int? KeepScans, int? KeepDays)
{
    public static RetentionDto From(RetentionSettings settings) => new(settings.KeepScans, settings.KeepDays);
}

/// <param name="KeepScans">1 to 10000, or empty for no limit.</param>
/// <param name="KeepDays">1 to 36500, or empty for no limit.</param>
public record RetentionRequest(int? KeepScans = null, int? KeepDays = null);

/// <param name="FollowInstallation">True to follow the installation's rule; the limits are then ignored.</param>
/// <param name="KeepScans">1 to 10000, or empty for no limit.</param>
/// <param name="KeepDays">1 to 36500, or empty for no limit.</param>
public record ProjectRetentionRequest(bool FollowInstallation = true, int? KeepScans = null, int? KeepDays = null);

/// <param name="Retention">The project's own rule; empty when it follows the installation's.</param>
public record ProjectRetentionDto(Guid ProjectId, RetentionDto? Retention);

/// <param name="Retention">The installation's rule, for projects without one of their own.</param>
/// <param name="DatabaseBytes">The whole database, as PostgreSQL reports it.</param>
/// <param name="Files">Files in the storage directory: screenshots, report files and audit evidence.</param>
/// <param name="FileBytes">Bytes of those files.</param>
/// <param name="Cleanups">The latest removals of scan data, newest first.</param>
public record StorageDto(
    RetentionDto Retention,
    long DatabaseBytes,
    int Files,
    long FileBytes,
    IReadOnlyList<ProjectStorageDto> Projects,
    IReadOnlyList<CleanupRecordDto> Cleanups);

/// <param name="Retention">The project's own rule; empty when it follows the installation's.</param>
/// <param name="Scans">The project's scans, including those whose results were removed.</param>
/// <param name="PrunedScans">Of those, the scans whose results were removed.</param>
/// <param name="DatabaseBytes">The size of the project's rows, without indexes; an estimate.</param>
/// <param name="Files">The project's files: screenshots, report files and audit evidence.</param>
public record ProjectStorageDto(
    Guid Id,
    string Name,
    RetentionDto? Retention,
    int Scans,
    int PrunedScans,
    long DatabaseBytes,
    int Files,
    long FileBytes);

/// <param name="Kind"><c>retention</c> for the clean-up under the retention rules, <c>scan</c> when someone deleted a scan, <c>project</c> when someone deleted all scan data of a project.</param>
/// <param name="ProjectName">Empty once the project is deleted.</param>
public record CleanupRecordDto(
    long Id,
    CleanupKind Kind,
    DateTimeOffset At,
    Guid? ProjectId,
    string? ProjectName,
    int Scans,
    int Pages,
    int Findings,
    int Reports,
    int Files,
    long Bytes);

/// <summary>How much was removed.</summary>
public record CleanupCountsDto(int Scans, int Pages, int Findings, int Reports, int Files, long Bytes)
{
    public static CleanupCountsDto From(CleanupCounts counts) =>
        new(counts.Scans, counts.Pages, counts.Findings, counts.Reports, counts.Files, counts.Bytes);
}
