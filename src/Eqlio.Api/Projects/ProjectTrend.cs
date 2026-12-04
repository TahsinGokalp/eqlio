using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Projects;

/// <summary>
/// A project's scans over time: the score and the counted issues by severity of each finished scan that checked a page,
/// and for each completed scan what changed since the completed scan before it (see <c>docs/trends.md</c>).
/// </summary>
public static class ProjectTrend
{
    /// <summary>The most scans a trend lists; with more in the range, the latest are listed.</summary>
    public const int MaxPoints = 500;

    internal static async Task<IResult> Get(
        Guid id, DateTimeOffset? from, DateTimeOffset? to, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (from is not null && to is not null && from > to)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["from"] = ["Choose a start before the end."] });
        }

        if (!await db.Projects.AnyAsync(project => project.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        return Results.Ok(await ForProjectAsync(db, id, from, to, cancellationToken));
    }

    /// <summary>The trend of project <paramref name="projectId"/> between <paramref name="from"/> and <paramref name="to"/>, both included.</summary>
    public static async Task<ProjectTrendDto> ForProjectAsync(
        EqlioDbContext db, Guid projectId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        // The scans a project score can come from (see ScoreQuery.ForProjectAsync).
        var query = db.Scans
            .AsNoTracking()
            .Where(scan => scan.ProjectId == projectId && scan.Mode != ScanMode.Flow &&
                           (scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Cancelled || scan.Status == ScanStatus.Interrupted) &&
                           scan.Pages.Any(page => page.Status == ScanPageStatus.Completed));
        if (from is { } start)
        {
            query = query.Where(scan => scan.CreatedAt >= start);
        }

        if (to is { } end)
        {
            query = query.Where(scan => scan.CreatedAt <= end);
        }

        var total = await query.CountAsync(cancellationToken);
        var scans = await query
            .OrderByDescending(scan => scan.CreatedAt)
            .ThenByDescending(scan => scan.Id)
            .Take(MaxPoints)
            .Select(scan => new
            {
                scan.Id,
                scan.CreatedAt,
                scan.Status,
                scan.Mode,
                scan.Trigger,
                scan.ComparedAt,
                scan.ComparedScanId,
                scan.ComparedPageCount,
                CheckedPages = scan.Pages.Count(page => page.Status == ScanPageStatus.Completed),
            })
            .ToListAsync(cancellationToken);
        scans.Reverse();

        var ids = scans.Select(scan => scan.Id).ToArray();
        var scores = await ScoreQuery.ForScansAsync(db, ids, cancellationToken);
        var stored = await db.ScanChanges
            .AsNoTracking()
            .Where(change => ids.Contains(change.ScanId))
            .GroupBy(change => new { change.ScanId, change.Kind })
            .Select(group => new { group.Key.ScanId, group.Key.Kind, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var storedCounts = stored.ToLookup(row => row.ScanId);

        var points = new List<TrendPointDto>(scans.Count);
        foreach (var scan in scans)
        {
            TrendChangesDto? changes = null;
            if (scan.Status == ScanStatus.Completed)
            {
                if (scan.ComparedAt is not null)
                {
                    // No earlier scan and no page count: there was nothing to compare with.
                    var compared = scan.ComparedScanId is not null || scan.ComparedPageCount is not null;
                    var counts = storedCounts[scan.Id].ToDictionary(row => row.Kind, row => row.Count);
                    changes = compared ? TrendChangesDto.Of(scan.ComparedScanId, counts) : null;
                }
                else if (await ScanComparison.PreviousAsync(db, scan.Id, cancellationToken) is { } previous
                         && await ScanComparison.CompareAsync(db, previous, scan.Id, cancellationToken) is { } result)
                {
                    // Finished before comparisons were stored: compared now, as the scan page does.
                    changes = TrendChangesDto.Of(result.EarlierScanId, result.Changes.Values.CountBy(kind => kind).ToDictionary());
                }
            }

            var score = scores[scan.Id];
            points.Add(new TrendPointDto(scan.Id, scan.CreatedAt, scan.Status, scan.Mode, scan.Trigger, scan.CheckedPages, score, changes));
        }

        return new ProjectTrendDto(projectId, from, to, AccessibilityScore.Version, total, points);
    }
}

/// <summary>A project's finished scans over time, oldest first.</summary>
/// <param name="ScoreVersion">The version of the score formula the scores are computed with.</param>
/// <param name="Total">The scans in the range; when more than <see cref="ProjectTrend.MaxPoints"/>, only the latest are listed.</param>
public record ProjectTrendDto(Guid ProjectId, DateTimeOffset? From, DateTimeOffset? To, int ScoreVersion, int Total, IReadOnlyList<TrendPointDto> Points);

/// <summary>One finished scan that checked at least one page.</summary>
/// <param name="CheckedPages">The pages the scan checked; the score is computed over them.</param>
/// <param name="Score">The score and the counted issues by severity, as on the scan.</param>
/// <param name="Changes">What changed since the completed scan before; empty for a scan that did not complete or had none before it.</param>
public record TrendPointDto(
    Guid ScanId,
    DateTimeOffset CreatedAt,
    ScanStatus Status,
    ScanMode Mode,
    ScanTrigger Trigger,
    int CheckedPages,
    ScanScore Score,
    TrendChangesDto? Changes);

/// <summary>How many issues are new, back again and fixed since the scan compared with.</summary>
/// <param name="ComparedScanId">The earlier scan; empty when it was deleted since.</param>
public record TrendChangesDto(Guid? ComparedScanId, int New, int Reopened, int Fixed)
{
    public static TrendChangesDto Of(Guid? comparedScanId, IReadOnlyDictionary<ScanChangeKind, int> counts) =>
        new(comparedScanId, counts.GetValueOrDefault(ScanChangeKind.New), counts.GetValueOrDefault(ScanChangeKind.Reopened), counts.GetValueOrDefault(ScanChangeKind.Fixed));
}
