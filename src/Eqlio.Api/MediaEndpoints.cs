using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Media;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>A page that shows a medium, with the element's selector there.</summary>
public record ScanMediaPageDto(long PageId, string PageUrl, string? PageTitle, string Selector);

/// <summary>
/// A video, audio element or embedded player found on the scan's pages; the same medium on several pages is listed
/// once, with every page.
/// </summary>
/// <param name="Kind"><c>video</c>, <c>audio</c> or <c>embed</c>.</param>
/// <param name="Duration">Length in seconds, when the browser had read it.</param>
/// <param name="Transcript">The text of a link or heading near it that may be a transcript; a guess, not a check.</param>
/// <param name="Verdict">A failure when the page shows a problem for certain; review when a person has to check.</param>
/// <param name="Findings">What to check, each with its WCAG criteria.</param>
public record ScanMediaDto(
    string Kind,
    string? Source,
    string? Provider,
    string? Name,
    bool Captions,
    bool Descriptions,
    bool Autoplay,
    bool Muted,
    bool Controls,
    bool Loop,
    double? Duration,
    bool Hidden,
    bool PauseNearby,
    string? Transcript,
    MediaVerdict Verdict,
    IReadOnlyList<MediaFinding> Findings,
    IReadOnlyList<ScanMediaPageDto> Pages);

/// <param name="Counts">Media of each kind in the scan, before the kind filter.</param>
/// <param name="Failures">Media with a failure, before the kind filter.</param>
/// <param name="Truncated">Whether some page had more media than were read.</param>
public record ScanMediaListDto(IReadOnlyDictionary<string, int> Counts, int Failures, bool Truncated, IReadOnlyList<ScanMediaDto> Media);

/// <summary>
/// The video, audio and embedded players found on a scan's pages (MD-01), with what can be told about their
/// captions, descriptions, transcripts and sound from the page alone (<c>docs/media.md</c>).
/// </summary>
public static class MediaEndpoints
{
    public static readonly IReadOnlyList<string> Kinds = ["video", "audio", "embed"];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void MapMediaEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/scans/{scanId:guid}/media", List)
            .WithTags("Scans")
            .WithSummary("The video, audio and embedded players found on the scan's pages, with what a person has to check")
            .WithQuery(("kind", "Only media of this kind: video, audio or embed"))
            .Produces<ScanMediaListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>How many media elements the scan's pages hold, for the scan page's link.</summary>
    public static async Task<int> CountAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<int>($"""
            SELECT COALESCE(SUM(jsonb_array_length(i."Data"->'media')), 0)::int AS "Value"
            FROM "ScanPageInventories" i JOIN "ScanPages" p ON p."Id" = i."PageId"
            WHERE p."ScanId" = {scanId} AND jsonb_typeof(i."Data"->'media') = 'array'
            """).SingleAsync(cancellationToken);

    private static async Task<IResult> List(Guid scanId, string? kind, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (kind is not null && !Kinds.Contains(kind))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["Use video, audio or embed."] });
        }

        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return Results.NotFound();
        }

        var rows = await db.Database.SqlQuery<MediaRow>($"""
            SELECT p."Id" AS "PageId", COALESCE(p."FinalUrl", p."Url") AS "PageUrl", p."Title" AS "PageTitle",
                   (i."Data"->'media')::text AS "Media",
                   COALESCE((i."Data"->>'mediaTruncated')::boolean, false) AS "Truncated"
            FROM "ScanPageInventories" i JOIN "ScanPages" p ON p."Id" = i."PageId"
            WHERE p."ScanId" = {scanId} AND jsonb_typeof(i."Data"->'media') = 'array'
              AND jsonb_array_length(i."Data"->'media') > 0
            ORDER BY p."Sequence"
            """).ToListAsync(cancellationToken);

        // The same medium on several pages is one item: grouped by everything but where it is on each page.
        var all = rows
            .SelectMany(row => (JsonSerializer.Deserialize<List<InventoryMedia>>(row.Media, JsonOptions) ?? [])
                .Select(media => (Row: row, Media: media)))
            .GroupBy(item => item.Media with { Selector = string.Empty, Name = null, Duration = null })
            .Select(group =>
            {
                var first = group.First().Media;
                var findings = MediaJudgement.Judge(first);
                return new ScanMediaDto(
                    first.Kind, first.Source, first.Provider, first.Name, first.Captions, first.Descriptions, first.Autoplay,
                    first.Muted, first.Controls, first.Loop, first.Duration, first.Hidden, first.PauseNearby, first.Transcript,
                    MediaJudgement.Verdict(findings),
                    findings,
                    [.. group.Select(item => new ScanMediaPageDto(item.Row.PageId, item.Row.PageUrl, item.Row.PageTitle, item.Media.Selector))]);
            })
            .ToList();

        var shown = all
            .Where(media => kind is null || media.Kind == kind)
            .OrderBy(media => media.Verdict)
            .ToList();
        return Results.Ok(new ScanMediaListDto(
            Kinds.ToDictionary(k => k, k => all.Count(media => media.Kind == k)),
            all.Count(media => media.Verdict == MediaVerdict.Failure),
            rows.Any(row => row.Truncated),
            shown));
    }

    private sealed record MediaRow(long PageId, string PageUrl, string? PageTitle, string Media, bool Truncated);
}
