using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Trackers;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Trackers;

/// <summary>
/// A project's connection to its issue tracker (GitHub, GitLab, Jira, Azure DevOps), and opening issues there. See
/// <c>docs/issue-trackers.md</c>.
/// </summary>
public static class IssueTrackerEndpoints
{
    public static void MapIssueTrackerEndpoints(this RouteGroupBuilder api)
    {
        var settings = api.MapGroup("/projects/{id:guid}/issue-tracker").WithTags("Issue trackers").RequireRole(UserRole.Admin);
        settings.MapGet("", Get)
            .WithSummary("The project's issue tracker connection; the token is never sent back")
            .Produces<IssueTrackerDto>()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        settings.MapPut("", Put)
            .WithSummary("Connect the project to an issue tracker, or change the connection; a token left out keeps the stored one")
            .Produces<IssueTrackerDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        settings.MapDelete("", Delete)
            .WithSummary("Remove the connection; issues already opened keep their links and are not opened again")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        settings.MapPost("/test", Test)
            .WithSummary("Check a connection (the one given, or the stored one) by reading the project in the tracker; nothing is changed")
            .Produces<IssueTrackerTestDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        settings.MapGet("/summary", Summary)
            .RequireRole(UserRole.Viewer)
            .WithSummary("Which tracker the project is connected to, for everyone who sees its issues; empty when none")
            .Produces<IssueTrackerSummaryDto>()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var issues = api.MapGroup("").WithTags("Issue trackers");
        issues.MapGet("/issues/{issueId:long}/tracker", GetLink)
            .WithSummary("The project's tracker, if one is connected, and the issue there that this issue was opened as, if any")
            .Produces<IssueTrackerStatusDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        issues.MapPost("/issues/{issueId:long}/tracker", Open)
            .WithSummary("Open the issue in the project's tracker; the screenshot is attached only when asked for. An issue is opened once")
            .Produces<IssueTrackerLinkDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        issues.MapPost("/issues/{issueId:long}/tracker/retry", Retry)
            .WithSummary("Try a failed step again: opening the issue, or telling the tracker it is fixed")
            .Produces<IssueTrackerLinkDto>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        issues.MapPost("/issues/{issueId:long}/tracker/refresh", Refresh)
            .WithSummary("Ask the tracker now whether the issue there is closed; Eqlio's status does not follow it")
            .Produces<IssueTrackerLinkDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        issues.MapPost("/projects/{id:guid}/issue-tracker/issues", OpenMany)
            .WithSummary("Open several issues in the project's tracker; those already opened are skipped")
            .Produces<IssueTrackerBulkDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Get(Guid id, EqlioDbContext db, SecretProtector secrets, IssueTrackerConnectors connectors, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var tracker = await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.ProjectId == id, cancellationToken);
        return tracker is null ? Results.NoContent() : Results.Ok(IssueTrackerDto.From(tracker, secrets, connectors));
    }

    private static async Task<IResult> Summary(Guid id, EqlioDbContext db, IssueTrackerConnectors connectors, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var tracker = await db.IssueTrackers.AsNoTracking().Where(t => t.ProjectId == id).Select(t => new { t.Kind, t.Enabled }).FirstOrDefaultAsync(cancellationToken);
        return tracker is null
            ? Results.NoContent()
            : Results.Ok(new IssueTrackerSummaryDto(tracker.Kind, tracker.Enabled, connectors.For(tracker.Kind).SupportsAttachments));
    }

    private static async Task<IResult> Put(
        Guid id,
        IssueTrackerRequest request,
        HttpContext context,
        EqlioDbContext db,
        SecretProtector secrets,
        TrackerHttp http,
        IssueTrackerConnectors connectors,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var tracker = await db.IssueTrackers.FirstOrDefaultAsync(t => t.ProjectId == id, cancellationToken);
        var (valid, errors) = await request.ValidateAsync(db, tracker, http, cancellationToken);
        if (valid is null)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        if (tracker is null)
        {
            tracker = new IssueTracker
            {
                Id = Guid.CreateVersion7(),
                ProjectId = id,
                Target = string.Empty,
                TokenCipher = string.Empty,
                CreatedAt = now,
            };
            db.IssueTrackers.Add(tracker);
        }

        valid.ApplyTo(tracker, secrets);
        tracker.UpdatedAt = now;
        var host = IssueTrackerSync.BaseUrl(tracker).Host;
        db.Record(
            context,
            SecurityEventKind.IssueTrackerChanged,
            $"{tracker.Kind} {host} {tracker.Target}" + (valid.Token is null ? string.Empty : " (token changed)"),
            projectId: id);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(IssueTrackerDto.From(tracker, secrets, connectors));
    }

    private static async Task<IResult> Delete(Guid id, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var tracker = await db.IssueTrackers.FirstOrDefaultAsync(t => t.ProjectId == id, cancellationToken);
        if (tracker is null)
        {
            return Results.NotFound();
        }

        db.IssueTrackers.Remove(tracker);
        db.Record(context, SecurityEventKind.IssueTrackerDeleted, $"{tracker.Kind} {IssueTrackerSync.BaseUrl(tracker).Host} {tracker.Target}", projectId: id);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> Test(
        Guid id,
        IssueTrackerRequest request,
        EqlioDbContext db,
        SecretProtector secrets,
        TrackerHttp http,
        IssueTrackerConnectors connectors,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var stored = await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.ProjectId == id, cancellationToken);
        var (valid, errors) = await request.ValidateAsync(db, stored, http, cancellationToken);
        if (valid is null)
        {
            return Results.ValidationProblem(errors);
        }

        var trial = new IssueTracker
        {
            ProjectId = id,
            Target = string.Empty,
            TokenCipher = stored?.TokenCipher ?? string.Empty,
        };
        valid.ApplyTo(trial, secrets);
        if (IssueTrackerSync.Connect(trial, secrets) is not { } connection)
        {
            return Results.Ok(new IssueTrackerTestDto(false, null, "The stored access token cannot be read (the key ring was lost); enter it again."));
        }

        try
        {
            var name = await connectors.For(trial.Kind).TestAsync(connection, cancellationToken);
            return Results.Ok(new IssueTrackerTestDto(true, name, null));
        }
        catch (TrackerException exception)
        {
            return Results.Ok(new IssueTrackerTestDto(false, null, exception.Message));
        }
    }

    private static async Task<IResult> GetLink(long issueId, EqlioDbContext db, IssueTrackerConnectors connectors, CancellationToken cancellationToken)
    {
        var projectId = await db.Issues.Where(i => i.Id == issueId).Select(i => (Guid?)i.ProjectId).FirstOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return Results.NotFound();
        }

        var tracker = await db.IssueTrackers.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .Select(t => new { t.Kind, t.Enabled })
            .FirstOrDefaultAsync(cancellationToken);
        var link = await db.IssueTrackerLinks.AsNoTracking().FirstOrDefaultAsync(l => l.IssueId == issueId, cancellationToken);
        return Results.Ok(new IssueTrackerStatusDto(
            tracker is null ? null : new IssueTrackerSummaryDto(tracker.Kind, tracker.Enabled, connectors.For(tracker.Kind).SupportsAttachments),
            link is null ? null : IssueTrackerLinkDto.From(link)));
    }

    private static async Task<IResult> Open(
        long issueId,
        OpenInTrackerRequest? request,
        HttpContext context,
        EqlioDbContext db,
        IIssueTrackerQueue queue,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var projectId = await db.Issues.Where(i => i.Id == issueId).Select(i => (Guid?)i.ProjectId).FirstOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return Results.NotFound();
        }

        var tracker = await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.ProjectId == projectId && t.Enabled, cancellationToken);
        if (tracker is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["tracker"] = ["The project is not connected to an issue tracker, or the connection is turned off."],
            });
        }

        var added = await IssueTrackerSync.AddLinksAsync(
            db, tracker, [issueId], request?.IncludeScreenshot ?? false, automatic: false, context.CurrentUser().Id, time.GetUtcNow(), cancellationToken);
        var link = await db.IssueTrackerLinks.AsNoTracking().FirstAsync(l => l.IssueId == issueId, cancellationToken);
        if (added.Count == 0)
        {
            return Results.Problem(
                title: "The issue has already been opened in the tracker.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["link"] = IssueTrackerLinkDto.From(link) });
        }

        queue.Run(link.Id);
        return Results.Accepted($"/api/issues/{issueId}/tracker", IssueTrackerLinkDto.From(link));
    }

    private static async Task<IResult> OpenMany(
        Guid id,
        OpenManyInTrackerRequest request,
        HttpContext context,
        EqlioDbContext db,
        IIssueTrackerQueue queue,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var ids = request.Ids?.Distinct().ToArray() ?? [];
        if (ids.Length is 0 or > IssueTrackerSync.MaxBulk)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["ids"] = [$"Choose from 1 to {IssueTrackerSync.MaxBulk} issues."] });
        }

        var known = await db.Issues.Where(i => ids.Contains(i.Id) && i.ProjectId == id).Select(i => i.Id).ToListAsync(cancellationToken);
        if (known.Count != ids.Length)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["ids"] = [$"Not issues of this project: {string.Join(", ", ids.Except(known))}."],
            });
        }

        var tracker = await db.IssueTrackers.AsNoTracking().FirstOrDefaultAsync(t => t.ProjectId == id && t.Enabled, cancellationToken);
        if (tracker is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["tracker"] = ["The project is not connected to an issue tracker, or the connection is turned off."],
            });
        }

        var added = await IssueTrackerSync.AddLinksAsync(
            db, tracker, ids, request.IncludeScreenshot ?? false, automatic: false, context.CurrentUser().Id, time.GetUtcNow(), cancellationToken);
        foreach (var linkId in added)
        {
            queue.Run(linkId);
        }

        return Results.Accepted(value: new IssueTrackerBulkDto(added.Count, ids.Length - added.Count));
    }

    private static async Task<IResult> Retry(long issueId, EqlioDbContext db, IIssueTrackerQueue queue, TimeProvider time, CancellationToken cancellationToken)
    {
        var link = await db.IssueTrackerLinks.FirstOrDefaultAsync(l => l.IssueId == issueId, cancellationToken);
        if (link is null)
        {
            return Results.NotFound();
        }

        var now = time.GetUtcNow();
        if (link.Status == TrackerLinkStatus.Failed)
        {
            link.Status = TrackerLinkStatus.Pending;
        }
        else if (link.FixStatus == TrackerFixStatus.Failed)
        {
            link.FixStatus = TrackerFixStatus.Pending;
        }
        else
        {
            return Results.Problem(title: "Nothing has failed.", statusCode: StatusCodes.Status409Conflict);
        }

        // A connection removed and added again: the link follows the project's present one.
        if (await db.IssueTrackers.Where(t => t.ProjectId == link.ProjectId).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(cancellationToken) is { } trackerId &&
            (link.TrackerId is null || link.Status == TrackerLinkStatus.Pending))
        {
            link.TrackerId = trackerId;
        }

        link.Attempts = 0;
        link.NextAttemptAt = now;
        link.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        queue.Run(link.Id);
        return Results.Accepted($"/api/issues/{issueId}/tracker", IssueTrackerLinkDto.From(link));
    }

    private static async Task<IResult> Refresh(long issueId, EqlioDbContext db, IssueTrackerSync sync, CancellationToken cancellationToken)
    {
        var link = await db.IssueTrackerLinks.FirstOrDefaultAsync(l => l.IssueId == issueId, cancellationToken);
        if (link is null)
        {
            return Results.NotFound();
        }

        var problem = await sync.RefreshAsync(link, cancellationToken);
        return problem is null
            ? Results.Ok(IssueTrackerLinkDto.From(link))
            : Results.Problem(title: problem, statusCode: StatusCodes.Status502BadGateway);
    }
}
