using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Projects;

public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this RouteGroupBuilder api)
    {
        var projects = api.MapGroup("/projects");

        projects.MapGet("/", List);
        projects.MapPost("/", Create);
        projects.MapGet("/{id:guid}", Show);
        projects.MapPut("/{id:guid}", Update);
        projects.MapDelete("/{id:guid}", Delete);
        projects.MapGet("/{id:guid}/scans", ListScans);
        projects.MapPost("/{id:guid}/scans", StartScan);
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Projects
            .AsNoTracking()
            .OrderBy(project => project.Name)
            .Select(project => new
            {
                Project = project,
                ScanCount = project.Scans.Count,
                LastScan = project.Scans
                    .OrderByDescending(scan => scan.CreatedAt)
                    .Select(scan => new { Scan = scan, IssueCount = scan.Issues.Count })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return Results.Ok(rows.Select(row => new ProjectSummary(
            row.Project.Id,
            row.Project.Name,
            row.Project.BaseUrl,
            row.ScanCount,
            row.LastScan is null ? null : ScanSummary.From(row.LastScan.Scan, row.Project, row.LastScan.IssueCount))));
    }

    private static async Task<IResult> Create(ProjectRequest request, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var project = new Project
        {
            Id = Guid.CreateVersion7(),
            Name = valid.Name,
            BaseUrl = valid.BaseUrl,
            DefaultLanguage = valid.DefaultLanguage,
            Settings = valid.Settings,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/projects/{project.Id}", ProjectDetail.From(project, scanCount: 0));
    }

    private static async Task<IResult> Show(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var row = await db.Projects
            .AsNoTracking()
            .Where(project => project.Id == id)
            .Select(project => new { Project = project, ScanCount = project.Scans.Count })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? Results.NotFound() : Results.Ok(ProjectDetail.From(row.Project, row.ScanCount));
    }

    private static async Task<IResult> Update(Guid id, ProjectRequest request, EqlioDbContext db, CancellationToken cancellationToken)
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

        project.Name = valid.Name;
        project.BaseUrl = valid.BaseUrl;
        project.DefaultLanguage = valid.DefaultLanguage;
        project.Settings = valid.Settings;
        project.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var scanCount = await db.Scans.CountAsync(scan => scan.ProjectId == id, cancellationToken);
        return Results.Ok(ProjectDetail.From(project, scanCount));
    }

    /// <summary>Deletes the project with all of its scans and their results.</summary>
    private static async Task<IResult> Delete(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        // Scans and their issues go with the project through the database's cascading delete.
        var deleted = await db.Projects.Where(project => project.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> ListScans(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var scans = await db.Scans
            .AsNoTracking()
            .Where(scan => scan.ProjectId == id)
            .OrderByDescending(scan => scan.CreatedAt)
            .Take(50)
            .Select(scan => new { Scan = scan, IssueCount = scan.Issues.Count })
            .ToListAsync(cancellationToken);

        return Results.Ok(scans.Select(row => ScanSummary.From(row.Scan, project, row.IssueCount)));
    }

    /// <summary>Queues a scan of the project's home address, or of another address on the same host.</summary>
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

        var url = project.BaseUrl;
        if (!string.IsNullOrWhiteSpace(request?.Url))
        {
            if (!ScanUrl.TryNormalize(request.Url, out var normalized))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["url"] = ["Enter a full http or https address."],
                });
            }

            var host = new Uri(project.BaseUrl).IdnHost;
            if (!string.Equals(new Uri(normalized).IdnHost, host, StringComparison.OrdinalIgnoreCase))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["url"] = [$"Enter an address on {host}."],
                });
            }

            url = normalized;
        }

        var scan = new Scan { Id = Guid.CreateVersion7(), ProjectId = project.Id, Url = url, CreatedAt = DateTimeOffset.UtcNow };
        db.Scans.Add(scan);
        await db.SaveChangesAsync(cancellationToken);

        jobs.Enqueue<IScanRunner>(runner => runner.RunAsync(scan.Id, CancellationToken.None));

        return Results.Created($"/api/scans/{scan.Id}", ScanSummary.From(scan, project, issueCount: 0));
    }
}

public record StartScanRequest(string? Url);

public record ProjectSummary(Guid Id, string Name, string BaseUrl, int ScanCount, ScanSummary? LastScan);

public record ProjectDetail(
    Guid Id,
    string Name,
    string BaseUrl,
    string DefaultLanguage,
    ScanSettings Settings,
    int ScanCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ProjectDetail From(Project project, int scanCount) =>
        new(
            project.Id,
            project.Name,
            project.BaseUrl,
            project.DefaultLanguage,
            project.Settings,
            scanCount,
            project.CreatedAt,
            project.UpdatedAt);
}
