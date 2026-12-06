using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>A text and background colour that failed the contrast check together, and on how many elements.</summary>
public record ContrastColorPairDto(string Foreground, string Background, int Occurrences);

/// <param name="ScanId">The scan the colours come from: the project's latest finished scan; null when it has none.</param>
/// <param name="Pairs">The colour pairs of its contrast failures, the most frequent first.</param>
public record ContrastColorListDto(Guid? ScanId, DateTimeOffset? ScanCreatedAt, IReadOnlyList<ContrastColorPairDto> Pairs);

/// <summary>
/// The colours of the contrast failures in a project's latest scan, for the palette tool (DS-01). Findings stored
/// before colours were kept, and those the engine could not measure, have none.
/// </summary>
public static class ContrastColorEndpoints
{
    /// <summary>Most colour pairs one answer holds.</summary>
    public const int PairLimit = 50;

    public static void MapContrastColorEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/projects/{projectId:guid}/contrast-colors", List)
            .WithTags("Projects")
            .WithSummary("The text and background colours of the contrast failures in the project's latest finished scan")
            .Produces<ContrastColorListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(Guid projectId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return Results.NotFound();
        }

        var scan = await db.Scans
            .Where(s => s.ProjectId == projectId &&
                        (s.Status == ScanStatus.Completed || s.Status == ScanStatus.Cancelled || s.Status == ScanStatus.Interrupted) &&
                        s.Pages.Any(page => page.Status == ScanPageStatus.Completed))
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new { s.Id, s.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return Results.Ok(new ContrastColorListDto(null, null, []));
        }

        var pairs = await db.ScanIssues
            .Where(i => i.ScanId == scan.Id && i.Kind == ScanIssueKind.Violation &&
                        ScanIssue.ContrastRules.Contains(i.RuleId) &&
                        i.ForegroundColor != null && i.BackgroundColor != null)
            .GroupBy(i => new { i.ForegroundColor, i.BackgroundColor })
            .Select(g => new { g.Key.ForegroundColor, g.Key.BackgroundColor, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.ForegroundColor)
            .ThenBy(g => g.BackgroundColor)
            .Take(PairLimit)
            .ToListAsync(cancellationToken);

        return Results.Ok(new ContrastColorListDto(
            scan.Id,
            scan.CreatedAt,
            [.. pairs.Select(p => new ContrastColorPairDto(p.ForegroundColor!, p.BackgroundColor!, p.Count))]));
    }
}
