using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

public static partial class IssueEndpoints
{
    /// <summary>How many issues of each group a scan's detail lists.</summary>
    public const int DetailChangeCount = 10;

    public const int DefaultChangeCount = 100;

    public const int MaxChangeCount = 1000;

    private static void MapComparisonEndpoints(RouteGroupBuilder issues)
    {
        issues.MapGet("/scans/{id:guid}/comparison", Comparison)
            .WithSummary("What changed since the scan before, or since another scan of the project: new, fixed, recurring and reopened issues")
            .WithQuery(
                ("with", "Another scan of the same project to compare with, earlier or later; without it, the completed scan before this one"),
                ("limit", $"Issues listed per group, from 0 to {MaxChangeCount} (default {DefaultChangeCount})"),
                ("lang", "Language of the success criterion names: en, tr, de, fr, es, it, nl, pt or pl"))
            .Produces<ScanComparisonDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Comparison(
        Guid id, Guid? with, int? limit, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (limit is < 0 or > MaxChangeCount)
        {
            errors["limit"] = [$"Enter a whole number from 0 to {MaxChangeCount}."];
        }

        if (with == id)
        {
            errors["with"] = ["Choose another scan."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var projectId = await db.Scans.Where(scan => scan.Id == id).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return Results.NotFound();
        }

        if (with is { } other)
        {
            var otherProject = await db.Scans.Where(scan => scan.Id == other).Select(scan => (Guid?)scan.ProjectId).FirstOrDefaultAsync(cancellationToken);
            if (otherProject is null)
            {
                return Results.NotFound();
            }

            if (otherProject != projectId)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["with"] = ["Choose a scan of the same project."] });
            }
        }

        var comparison = await ComparisonAsync(db, id, with, limit ?? DefaultChangeCount, CriterionDto.Language(lang), cancellationToken);
        return Results.Ok(comparison);
    }

    /// <summary>
    /// What changed between scan <paramref name="scanId"/> and scan <paramref name="with"/>, or, without it, the
    /// completed scan before it: the comparison stored with the scan when there is one, computed otherwise. Null for a
    /// scan that is not completed and is not compared with a given scan.
    /// </summary>
    internal static async Task<ScanComparisonDto?> ComparisonAsync(
        EqlioDbContext db, Guid scanId, Guid? with, int limit, string language, CancellationToken cancellationToken)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == scanId)
            .Select(s => new { s.Status, s.ComparedAt, s.ComparedScanId, s.ComparedPageCount })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return null;
        }

        Guid? earlierId;
        Guid laterId;
        int commonPages;
        IReadOnlyDictionary<long, ScanChangeKind> changes;
        var stored = false;
        if (with is null && scan.ComparedAt is not null)
        {
            // No earlier scan and no page count: there was nothing to compare with. With a page count, the earlier scan was deleted since.
            if (scan.ComparedScanId is null && scan.ComparedPageCount is null)
            {
                return ScanComparisonDto.Nothing(scanId, stored: true);
            }

            earlierId = scan.ComparedScanId;
            laterId = scanId;
            commonPages = scan.ComparedPageCount ?? 0;
            changes = await db.ScanChanges
                .AsNoTracking()
                .Where(change => change.ScanId == scanId)
                .ToDictionaryAsync(change => change.IssueId, change => change.Kind, cancellationToken);
            stored = true;
        }
        else
        {
            if (with is null && scan.Status != ScanStatus.Completed)
            {
                return null;
            }

            var other = with ?? await ScanComparison.PreviousAsync(db, scanId, cancellationToken);
            if (other is null)
            {
                return ScanComparisonDto.Nothing(scanId, stored: false);
            }

            var result = await ScanComparison.CompareAsync(db, other.Value, scanId, cancellationToken);
            if (result is null)
            {
                return ScanComparisonDto.Nothing(scanId, stored: false);
            }

            (earlierId, laterId, commonPages, changes) = (result.EarlierScanId, result.LaterScanId, result.CommonPageCount, result.Changes);
        }

        var earlierCreated = earlierId is null ? null : await db.Scans.Where(s => s.Id == earlierId).Select(s => (DateTimeOffset?)s.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        var laterCreated = await db.Scans.Where(s => s.Id == laterId).Select(s => (DateTimeOffset?)s.CreatedAt).FirstOrDefaultAsync(cancellationToken);

        async Task<ScanChangeGroupDto> GroupAsync(ScanChangeKind kind)
        {
            var ids = changes.Where(change => change.Value == kind).Select(change => change.Key).ToArray();
            // Fixed issues are shown as the earlier scan found them; the others as the later scan did.
            var source = kind == ScanChangeKind.Fixed ? earlierId : laterId;
            if (ids.Length == 0 || limit == 0 || source is null)
            {
                return new ScanChangeGroupDto(ids.Length, []);
            }

            var occurrences = await Occurrences(db, db.ScanIssues.Where(o => o.ScanId == source && o.IssueId != null && ids.Contains(o.IssueId.Value)))
                .ToListAsync(cancellationToken);
            var items = Group(occurrences, language)
                .OrderBy(group => ImpactRank(group.Impact))
                .ThenByDescending(group => group.PageCount)
                .ThenBy(group => group.RuleId, StringComparer.Ordinal)
                .ThenBy(group => group.Id)
                .Take(limit)
                .ToList();
            return new ScanChangeGroupDto(ids.Length, items);
        }

        return new ScanComparisonDto(
            scanId,
            earlierId,
            earlierCreated,
            laterId,
            laterCreated,
            commonPages,
            stored,
            await GroupAsync(ScanChangeKind.New),
            await GroupAsync(ScanChangeKind.Reopened),
            await GroupAsync(ScanChangeKind.Fixed),
            await GroupAsync(ScanChangeKind.Recurring));
    }
}

/// <summary>What changed between two scans of a project (see <c>docs/comparison.md</c>).</summary>
/// <param name="ScanId">The scan asked about.</param>
/// <param name="EarlierScanId">The earlier of the two scans; empty when there was nothing to compare with, or that scan was deleted.</param>
/// <param name="LaterScanId">The later of the two scans; empty when there was nothing to compare with.</param>
/// <param name="CommonPageCount">The pages both scans checked; only issues on them are compared.</param>
/// <param name="Stored">Whether this is the comparison stored with the scan when it finished, rather than one computed now.</param>
/// <param name="New">Found by the later scan only and never before.</param>
/// <param name="Reopened">Found by the later scan only, but also by a scan before the earlier one: it came back.</param>
/// <param name="Fixed">Found by the earlier scan only; the later one checked every page it was on and did not find it.</param>
/// <param name="Recurring">Found by both scans.</param>
public record ScanComparisonDto(
    Guid ScanId,
    Guid? EarlierScanId,
    DateTimeOffset? EarlierCreatedAt,
    Guid? LaterScanId,
    DateTimeOffset? LaterCreatedAt,
    int CommonPageCount,
    bool Stored,
    ScanChangeGroupDto New,
    ScanChangeGroupDto Reopened,
    ScanChangeGroupDto Fixed,
    ScanChangeGroupDto Recurring)
{
    public static ScanComparisonDto Nothing(Guid scanId, bool stored) =>
        new(scanId, null, null, null, null, 0, stored, ScanChangeGroupDto.Empty, ScanChangeGroupDto.Empty, ScanChangeGroupDto.Empty, ScanChangeGroupDto.Empty);
}

/// <summary>The issues of one kind of change.</summary>
/// <param name="Count">All issues of the group.</param>
/// <param name="Items">Up to the asked number of them, most severe first; a fixed issue as the earlier scan found it.</param>
public record ScanChangeGroupDto(int Count, IReadOnlyList<IssueGroupDto> Items)
{
    public static readonly ScanChangeGroupDto Empty = new(0, []);
}
