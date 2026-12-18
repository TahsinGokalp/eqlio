using Eqlio.Api.Accounts;
using Eqlio.Api.Teams;
using Eqlio.Core.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Eqlio.Api.Projects;

public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this RouteGroupBuilder api)
    {
        var projects = api.MapGroup("/projects").WithTags("Projects");

        projects.MapGet("/", List)
            .WithSummary("All projects by name, each with its number of scans, its latest scan and its score")
            .Produces<IReadOnlyList<ProjectSummary>>();
        projects.MapPost("/", Create).RequireRole(UserRole.Admin)
            .WithSummary("Create a project; its name must not be taken by another project, whatever the case")
            .Produces<ProjectDetail>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        projects.MapGet("/{id:guid}", Show)
            .WithSummary("One project with its settings and its score")
            .Produces<ProjectDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPut("/{id:guid}", Update).RequireRole(UserRole.Admin)
            .WithSummary("Replace a project's name, home address, language and settings")
            .Produces<ProjectDetail>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPut("/{id:guid}/toolbar", UpdateToolbar).RequireRole(UserRole.Admin)
            .WithTags("Toolbar")
            .WithSummary("Replace the project's visitor toolbar settings: position, colour, language and the settings it offers")
            .Produces<ToolbarSettings>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPut("/{id:guid}/schedule", UpdateSchedule).RequireRole(UserRole.Admin)
            .WithSummary("Replace the project's scan schedule: off, daily, weekly on chosen days or monthly on a day, at a time in a time zone")
            .Produces<ProjectScheduleDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapDelete("/{id:guid}", Delete).RequireRole(UserRole.Admin)
            .WithSummary("Delete a project with all of its scans and their results")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapGet("/{id:guid}/scans", ListScans)
            .WithTags("Scans")
            .WithSummary("The project's 50 most recent scans")
            .Produces<IReadOnlyList<ScanSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapGet("/{id:guid}/trend", ProjectTrend.Get)
            .WithSummary("The project's finished scans over time, oldest first: each one's score, counted issues by severity, and new, back again and fixed issues")
            .WithQuery(
                ("from", "Only scans started at or after this time (ISO 8601)"),
                ("to", "Only scans started at or before this time (ISO 8601)"))
            .Produces<ProjectTrendDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPost("/{id:guid}/scans", StartScan)
            .WithTags("Scans")
            .WithSummary("Queue a scan: the whole site, one page (url), or a crawl from a page (url and mode site)")
            .Produces<ScanSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var access = await context.ProjectAccessAsync();
        var teams = await TeamNamesAsync(db, cancellationToken);
        var rows = await access.Filter(db.Projects)
            .AsNoTracking()
            .OrderBy(project => project.Name)
            .Select(project => new
            {
                Project = project,
                ScanCount = project.Scans.Count,
                LastScan = project.Scans
                    .OrderByDescending(scan => scan.CreatedAt)
                    .Select(scan => new
                    {
                        Scan = scan,
                        IssueCount = scan.Issues.Count(issue => issue.Kind == ScanIssueKind.Violation),
                        NeedsReviewCount = scan.Issues.Count(issue => issue.Kind == ScanIssueKind.NeedsReview),
                        PageCount = scan.Pages.Count(page => page.Reason != ScanPageReason.Robots),
                        PagesDone = scan.Pages.Count(page => page.Reason != ScanPageReason.Robots &&
                                                             page.Status != ScanPageStatus.Queued &&
                                                             page.Status != ScanPageStatus.Running),
                    })
                    .FirstOrDefault(),
                // The scan the project's score comes from (see ScoreQuery.ForProjectAsync).
                ScoredScan = project.Scans
                    .Where(scan => scan.Mode != ScanMode.Flow && (scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Cancelled || scan.Status == ScanStatus.Interrupted) &&
                                   scan.Pages.Any(page => page.Status == ScanPageStatus.Completed))
                    .OrderByDescending(scan => scan.CreatedAt)
                    .Select(scan => new { scan.Id, scan.CreatedAt })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var scores = await ScoreQuery.ForScansAsync(
            db,
            [
                .. rows.Where(row => row.LastScan is not null).Select(row => row.LastScan!.Scan.Id),
                .. rows.Where(row => row.ScoredScan is not null).Select(row => row.ScoredScan!.Id),
            ],
            cancellationToken);
        return Results.Ok(rows.Select(row => new ProjectSummary(
            row.Project.Id,
            row.Project.Name,
            row.Project.BaseUrl,
            row.ScanCount,
            row.LastScan is null
                ? null
                : ScanSummary.From(row.LastScan.Scan, row.Project, row.LastScan.IssueCount, row.LastScan.NeedsReviewCount, row.LastScan.PageCount, row.LastScan.PagesDone, scores[row.LastScan.Scan.Id]),
            row.ScoredScan is null
                ? null
                : ProjectScore.From(row.ScoredScan.Id, row.ScoredScan.CreatedAt, scores[row.ScoredScan.Id]),
            ProjectTeam.Of(row.Project.TeamId, teams),
            access.RoleIn(row.Project.TeamId)!.Value)));
    }

    /// <summary>The names of the teams by id.</summary>
    internal static Task<Dictionary<Guid, string>> TeamNamesAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        db.Teams.AsNoTracking().ToDictionaryAsync(team => team.Id, team => team.Name, cancellationToken);

    /// <summary>
    /// The team a create or update asks for, checked: <c>none</c> for a general project, a team's id, or nothing
    /// to keep the project's team. Only owners and administrators move projects between teams.
    /// </summary>
    private static async Task<(bool Keep, Guid? Team, IResult? Error)> TeamChoiceAsync(
        string? team, Guid? current, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (team is null)
        {
            return (true, current, null);
        }

        Guid? chosen = null;
        if (team != ProjectRequest.NoTeam)
        {
            if (!Guid.TryParse(team, out var id) || !await db.Teams.AnyAsync(t => t.Id == id, cancellationToken))
            {
                return (false, null, Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["team"] = ["Choose a team, or none for a general project."],
                }));
            }

            chosen = id;
        }

        if (chosen != current && !ProjectAccess.SeesEverything(context.CurrentUser().InstallationRole))
        {
            return (false, null, RoleMiddleware.Forbidden());
        }

        return (false, chosen, null);
    }

    private static async Task<IResult> Create(ProjectRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await NameTakenAsync(db, valid.Name, except: null, cancellationToken))
        {
            return NameTaken();
        }

        var (_, team, teamError) = await TeamChoiceAsync(request.Team, null, context, db, cancellationToken);
        if (teamError is not null)
        {
            return teamError;
        }

        var now = DateTimeOffset.UtcNow;
        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            Name = valid.Name,
            BaseUrl = valid.BaseUrl,
            DefaultLanguage = valid.DefaultLanguage,
            Settings = valid.Settings,
            TeamId = team,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Projects.Add(project);
        db.Record(context, SecurityEventKind.ProjectCreated, project.Name, projectId: project.Id, recordType: "project", recordId: project.Id.ToString(),
            changes: (null, AuditChanges.Snapshot(AuditFields(project))));
        if (!await TrySaveNameAsync(db, cancellationToken))
        {
            return NameTaken();
        }

        return Results.Created($"/api/projects/{project.Id}", ProjectDetail.From(
            project, scanCount: 0, team: await TeamOfAsync(db, project.TeamId, cancellationToken), role: context.CurrentUser().Role));
    }

    /// <summary>Whether another project already has this name; case does not count, so "Shop" and "shop" clash.</summary>
    private static Task<bool> NameTakenAsync(EqlioDbContext db, string name, Guid? except, CancellationToken cancellationToken) =>
        // Both sides are lowered by the database, so they follow the same rules.
        db.Projects.AnyAsync(project => project.Id != except && project.Name.ToLower() == name.ToLower(), cancellationToken);

    /// <summary>
    /// Saves a new or renamed project. The name check above leaves a moment in which another request can take the same
    /// name; the database's unique index then refuses the second one, which is answered like any name taken.
    /// </summary>
    private static async Task<bool> TrySaveNameAsync(EqlioDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException failure) when (failure.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: Project.NameIndex,
        })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static IResult NameTaken() => Results.Conflict(new ErrorCodeDto("projectNameTaken"));

    private static async Task<IResult> Show(Guid id, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var row = await db.Projects
            .AsNoTracking()
            .Where(project => project.Id == id)
            .Select(project => new { Project = project, ScanCount = project.Scans.Count })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return Results.NotFound();
        }

        var score = await ScoreQuery.ForProjectAsync(db, id, cancellationToken);
        return Results.Ok(ProjectDetail.From(
            row.Project, row.ScanCount, score, await TeamOfAsync(db, row.Project.TeamId, cancellationToken), context.CurrentUser().Role));
    }

    private static async Task<IResult> Update(Guid id, ProjectRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await NameTakenAsync(db, valid.Name, except: id, cancellationToken))
        {
            return NameTaken();
        }

        var (_, team, teamError) = await TeamChoiceAsync(request.Team, project.TeamId, context, db, cancellationToken);
        if (teamError is not null)
        {
            return teamError;
        }

        var before = AuditFields(project);
        var teamChanged = project.TeamId != team;
        project.TeamId = team;
        project.Name = valid.Name;
        project.BaseUrl = valid.BaseUrl;
        project.DefaultLanguage = valid.DefaultLanguage;
        project.Settings = valid.Settings;
        project.UpdatedAt = DateTimeOffset.UtcNow;
        RecordChange(context, db, project, "settings", before, AuditFields(project));
        if (!await TrySaveNameAsync(db, cancellationToken))
        {
            return NameTaken();
        }

        if (teamChanged)
        {
            // People who cannot work on the project in its new team are no longer given its issues.
            await IssueAssignments.ReleaseWithoutAccessAsync(db, null, id, context.CurrentUser().Id, DateTimeOffset.UtcNow, cancellationToken);
        }

        var scanCount = await db.Scans.CountAsync(scan => scan.ProjectId == id, cancellationToken);
        return Results.Ok(ProjectDetail.From(
            project, scanCount, team: await TeamOfAsync(db, project.TeamId, cancellationToken), role: context.CurrentUser().Role));
    }

    private static async Task<IResult> UpdateToolbar(Guid id, ToolbarRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var toolbar, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        RecordChange(context, db, project, "toolbar", new { project.Toolbar }, new { Toolbar = toolbar });
        project.Toolbar = toolbar;
        project.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(toolbar);
    }

    /// <summary>Stores the schedule and changes the project's recurring job to match; the next run is counted from now.</summary>
    private static async Task<IResult> UpdateSchedule(
        Guid id, ScheduleRequest request, HttpContext context, EqlioDbContext db, IRecurringJobManager recurring, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var schedule, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        RecordChange(context, db, project, "schedule", new { project.Schedule }, new { Schedule = schedule });
        project.Schedule = schedule;
        project.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        ScheduledScans.Sync(recurring, project.Id, schedule);
        return Results.Ok(ProjectScheduleDto.From(project, DateTimeOffset.UtcNow));
    }

    /// <summary>Deletes the project with all of its scans and their results.</summary>
    private static async Task<IResult> Delete(
        Guid id, HttpContext context, EqlioDbContext db, EvidenceStore evidence, IRecurringJobManager recurring, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var scans = await db.Scans.Where(scan => scan.ProjectId == id).Select(scan => scan.Id).ToListAsync(cancellationToken);

        // Scans and their issues go with the project through the database's cascading delete.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await db.Projects.Where(project => project.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        db.Record(context, SecurityEventKind.ProjectDeleted, project.Name, projectId: id, recordType: "project", recordId: id.ToString(),
            changes: (AuditChanges.Snapshot(new { project.Name, project.BaseUrl, project.DefaultLanguage, project.Settings, Scans = scans.Count }), null));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        ScheduledScans.Remove(recurring, id);

        // A scan still running removes what it writes later itself; the worker also clears leftovers.
        foreach (var scan in scans)
        {
            evidence.DeleteScan(scan);
        }

        evidence.DeleteSignLanguageProject(id);
        evidence.DeleteAudioVersionProject(id);
        return Results.NoContent();
    }

    /// <summary>The fields of a project the audit log compares.</summary>
    private static object AuditFields(Project project) =>
        new { project.Name, project.BaseUrl, project.DefaultLanguage, project.Settings, project.TeamId };

    private static async Task<ProjectTeam?> TeamOfAsync(EqlioDbContext db, Guid? teamId, CancellationToken cancellationToken) =>
        teamId is null
            ? null
            : await db.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(t => new ProjectTeam(t.Id, t.Name)).FirstOrDefaultAsync(cancellationToken);

    /// <summary>Records a change of a project's settings, when anything changed.</summary>
    internal static void RecordChange(HttpContext context, EqlioDbContext db, Project project, string part, object? before, object? after)
    {
        var changes = AuditChanges.Compare(before, after);
        if (changes.Before is null && changes.After is null)
        {
            return;
        }

        db.Record(context, SecurityEventKind.ProjectChanged, $"{project.Name}: {part}", projectId: project.Id, recordType: "project",
            recordId: project.Id.ToString(), changes: changes);
    }

    private static async Task<IResult> ListScans(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var rows = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.ProjectId == id)
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(ScanRow.Projection)
            .ToListAsync(cancellationToken);

        var scores = await ScoreQuery.ForScansAsync(db, [.. rows.Select(row => row.Scan.Id)], cancellationToken);
        return Results.Ok(rows.Select(row => row.ToSummary(scores[row.Scan.Id])));
    }

    /// <summary>
    /// Queues a scan. Without an address the whole site is scanned from the home address, as the project's
    /// settings say; with an address only that page is scanned, unless <c>mode</c> is <c>site</c>.
    /// </summary>
    private static async Task<IResult> StartScan(
        Guid id,
        StartScanRequest? request,
        EqlioDbContext db,
        IBackgroundJobClient jobs,
        CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var (scan, errors) = await QueueScanAsync(db, jobs, project, request?.Url, request?.Mode, cancellationToken);
        if (scan is null)
        {
            return Results.ValidationProblem(errors!);
        }

        return Results.Created($"/api/scans/{scan.Id}", ScanSummary.From(scan, project, issueCount: 0, needsReviewCount: 0, pageCount: 0, pagesDone: 0));
    }

    /// <summary>
    /// Queues a scan of the project: the whole site from its home address without <paramref name="url"/>, otherwise
    /// that page, unless <paramref name="mode"/> is <c>site</c>. Answers the errors of a bad address or mode instead.
    /// Used by the endpoint and by the MCP tools.
    /// </summary>
    public static async Task<(Scan? Scan, Dictionary<string, string[]>? Errors)> QueueScanAsync(
        EqlioDbContext db, IBackgroundJobClient jobs, Project project, string? url, string? mode, CancellationToken cancellationToken)
    {
        var address = project.BaseUrl;
        if (!string.IsNullOrWhiteSpace(url))
        {
            if (!ScanUrl.TryNormalize(url, out var normalized))
            {
                return (null, new Dictionary<string, string[]> { ["url"] = ["Enter a full http or https address."] });
            }

            var host = new Uri(project.BaseUrl).IdnHost;
            if (!string.Equals(new Uri(normalized).IdnHost, host, StringComparison.OrdinalIgnoreCase))
            {
                return (null, new Dictionary<string, string[]> { ["url"] = [$"Enter an address on {host}."] });
            }

            address = normalized;
        }

        ScanMode scanMode;
        if (string.IsNullOrWhiteSpace(mode))
        {
            scanMode = string.IsNullOrWhiteSpace(url) ? ScanMode.Site : ScanMode.Page;
        }
        else if (!Enum.TryParse(mode.Trim(), ignoreCase: true, out scanMode) || !Enum.IsDefined(scanMode) || scanMode == ScanMode.Flow)
        {
            return (null, new Dictionary<string, string[]> { ["mode"] = ["Choose one of: site, page."] });
        }

        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = address,
            Mode = scanMode,
            Settings = project.Settings.Copy(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(scan);
        await db.SaveChangesAsync(cancellationToken);

        ScheduledScans.EnqueueScan(jobs, scan.Id, scan.Trigger);
        return (scan, null);
    }
}

/// <param name="Url">The address to start at; the project's home address when empty.</param>
/// <param name="Mode"><c>site</c> or <c>page</c>; <c>page</c> when an address is given, <c>site</c> otherwise.</param>
public record StartScanRequest(string? Url, string? Mode = null);

/// <param name="Score">The project's score: that of its latest finished scan that checked at least one page.</param>
/// <param name="Team">The team the project belongs to; empty for a general project.</param>
/// <param name="Role">What the signed-in user may do in this project: their team role's equivalent in a team's project, otherwise their own role.</param>
public record ProjectSummary(
    Guid Id, string Name, string BaseUrl, int ScanCount, ScanSummary? LastScan, ProjectScore? Score = null, ProjectTeam? Team = null,
    UserRole Role = UserRole.Viewer);

/// <summary>The team a project belongs to.</summary>
public record ProjectTeam(Guid Id, string Name)
{
    public static ProjectTeam? Of(Guid? id, IReadOnlyDictionary<Guid, string> names) =>
        id is { } team && names.TryGetValue(team, out var name) ? new ProjectTeam(team, name) : null;
}

public record ProjectDetail(
    Guid Id,
    string Name,
    string BaseUrl,
    string DefaultLanguage,
    ScanSettings Settings,
    ToolbarSettings Toolbar,
    int ScanCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    ProjectScore? Score = null,
    ProjectScheduleDto? Schedule = null,
    ProjectTeam? Team = null,
    UserRole Role = UserRole.Viewer)
{
    public static ProjectDetail From(Project project, int scanCount, ProjectScore? score = null, ProjectTeam? team = null, UserRole role = UserRole.Viewer) =>
        new(
            project.Id,
            project.Name,
            project.BaseUrl,
            project.DefaultLanguage,
            project.Settings,
            project.Toolbar ?? new ToolbarSettings(),
            scanCount,
            project.CreatedAt,
            project.UpdatedAt,
            score,
            ProjectScheduleDto.From(project, DateTimeOffset.UtcNow),
            team,
            role);
}

/// <param name="Schedule">When the site is scanned on its own; empty when it is not.</param>
/// <param name="NextRunAt">When the schedule next comes due; empty without a schedule.</param>
/// <param name="LastRunAt">When the schedule last came due; empty if it has not yet.</param>
/// <param name="LastOutcome"><c>started</c> when a scan was started then, <c>skipped</c> when a scan of the project was still waiting or running.</param>
/// <param name="LastScanId">The scan the schedule last started, or the one it skipped for.</param>
public record ProjectScheduleDto(
    ScanSchedule? Schedule,
    DateTimeOffset? NextRunAt,
    DateTimeOffset? LastRunAt,
    ScheduledRunOutcome? LastOutcome,
    Guid? LastScanId)
{
    public static ProjectScheduleDto From(Project project, DateTimeOffset now) =>
        new(
            project.Schedule,
            project.Schedule?.NextRunAfter(now),
            project.ScheduleLastRunAt,
            project.ScheduleLastOutcome,
            project.ScheduleLastScanId);
}
