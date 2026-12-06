using System.Globalization;
using System.Text;
using Eqlio.Core.Data;
using Eqlio.Core.Links;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>A page with the link on it, and the link's text there.</summary>
/// <param name="SkipLink">Whether the link is a skip link on this page.</param>
public record ScanLinkOccurrenceDto(long PageId, string PageUrl, string? PageTitle, string? Text, bool SkipLink);

/// <param name="Criterion">
/// The WCAG criterion the link fails: <c>2.4.1</c> for a skip link whose target is missing; null otherwise. Broken
/// links do not count in the score.
/// </param>
public record ScanLinkDto(
    long Id,
    string Url,
    bool External,
    LinkStatus Status,
    LinkProblem? Problem,
    int? HttpStatus,
    string? FinalUrl,
    int Redirects,
    string? Criterion,
    IReadOnlyList<ScanLinkOccurrenceDto> Occurrences);

/// <param name="Counts">Links of each status in the scan, before the filters.</param>
/// <param name="Pending">Whether some links have not been checked yet (the scan is still running).</param>
/// <param name="Total">Links that match the filters; at most <see cref="LinkEndpoints.ListLimit"/> are in <paramref name="Links"/>.</param>
public record ScanLinkListDto(
    IReadOnlyDictionary<LinkStatus, int> Counts,
    bool Pending,
    int Total,
    IReadOnlyList<ScanLinkDto> Links);

/// <summary>
/// The links a site scan found on its pages and what the broken-link check made of them (SC-15). Broken links are
/// listed, not scored; a broken skip link names criterion 2.4.1.
/// </summary>
public static class LinkEndpoints
{
    /// <summary>Most links one list answer holds; the CSV file holds them all.</summary>
    public const int ListLimit = 1000;

    public static readonly IReadOnlyList<string> CsvHeader =
    [
        "link", "external", "status", "problem", "http_status", "redirects", "final_url", "criterion", "page", "link_text", "skip_link",
    ];

    public static void MapLinkEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/scans/{scanId:guid}/links", List)
            .WithTags("Scans")
            .WithSummary("The links on the scan's pages with the broken-link check's result and the pages they are on; broken links are not scored")
            .WithQuery(
                ("status", "Only links with this result: ok, warning, broken, unverified, skipped or pending"),
                ("scope", "internal (on the scanned site) or external (other sites)"))
            .Produces<ScanLinkListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        api.MapGet("/scans/{scanId:guid}/links/export", Export)
            .WithTags("Scans")
            .WithSummary("The links of the scan as CSV, one row per link and page")
            .WithQuery(
                ("status", "Only links with this result: ok, warning, broken, unverified, skipped or pending"),
                ("scope", "internal or external"),
                ("lang", "The interface language; decides the default separator"),
                ("delimiter", "comma or semicolon"))
            .Produces(StatusCodes.Status200OK, contentType: IssueCsv.ContentType)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static bool TryParseFilters(string? status, string? scope, out LinkStatus? parsedStatus, out bool? external, out IResult? error)
    {
        parsedStatus = null;
        external = null;
        error = null;
        var errors = new Dictionary<string, string[]>();
        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<LinkStatus>(status, ignoreCase: true, out var value) && Enum.IsDefined(value) && !char.IsDigit(status[0]))
            {
                parsedStatus = value;
            }
            else
            {
                errors["status"] = ["Use ok, warning, broken, unverified, skipped or pending."];
            }
        }

        switch (scope)
        {
            case null or "":
                break;
            case "internal":
                external = false;
                break;
            case "external":
                external = true;
                break;
            default:
                errors["scope"] = ["Use internal or external."];
                break;
        }

        if (errors.Count > 0)
        {
            error = Results.ValidationProblem(errors);
            return false;
        }

        return true;
    }

    private static async Task<(int Total, List<ScanLinkDto> Links)?> LoadAsync(
        EqlioDbContext db, Guid scanId, LinkStatus? status, bool? external, int? limit, CancellationToken cancellationToken)
    {
        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return null;
        }

        var query = db.ScanLinks.AsNoTracking().Where(l => l.ScanId == scanId);
        if (status is { } onlyStatus)
        {
            query = query.Where(l => l.Status == onlyStatus);
        }

        if (external is { } onlyExternal)
        {
            query = query.Where(l => l.External == onlyExternal);
        }

        var total = await query.CountAsync(cancellationToken);
        // Broken first, then the rest; within each, on the site first and by address.
        var ordered = query
            .OrderBy(l => l.Status == LinkStatus.Broken ? 0 : l.Status == LinkStatus.Unverified ? 1 : l.Status == LinkStatus.Warning ? 2 : 3)
            .ThenBy(l => l.External)
            .ThenBy(l => l.Url);
        var links = await (limit is { } take ? ordered.Take(take) : ordered)
            .Include(l => l.Occurrences)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var pageIds = links.SelectMany(l => l.Occurrences).Select(o => o.PageId).Distinct().ToList();
        var pages = await db.ScanPages.AsNoTracking()
            .Where(p => pageIds.Contains(p.Id))
            .Select(p => new { p.Id, Url = p.FinalUrl ?? p.Url, p.Title, p.Sequence })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return (total, links.Select(l =>
            {
                var occurrences = l.Occurrences
                    .Where(o => pages.ContainsKey(o.PageId))
                    .OrderBy(o => pages[o.PageId].Sequence)
                    .Select(o => new ScanLinkOccurrenceDto(o.PageId, pages[o.PageId].Url, pages[o.PageId].Title, o.Text, o.SkipLink))
                    .ToList();
                var criterion = l.Status == LinkStatus.Broken && occurrences.Any(o => o.SkipLink) ? ScanLink.SkipLinkCriterion : null;
                return new ScanLinkDto(
                    l.Id, l.Url, l.External, l.Status, l.Problem, l.HttpStatus, l.FinalUrl, l.Redirects, criterion, occurrences);
            })
            .ToList());
    }

    private static async Task<IResult> List(Guid scanId, string? status, string? scope, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryParseFilters(status, scope, out var onlyStatus, out var external, out var error))
        {
            return error!;
        }

        if (await LoadAsync(db, scanId, onlyStatus, external, ListLimit, cancellationToken) is not { } loaded)
        {
            return Results.NotFound();
        }

        var counts = await db.ScanLinks.AsNoTracking()
            .Where(l => l.ScanId == scanId)
            .GroupBy(l => l.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);

        return Results.Ok(new ScanLinkListDto(
            Enum.GetValues<LinkStatus>().ToDictionary(s => s, s => counts.GetValueOrDefault(s)),
            counts.GetValueOrDefault(LinkStatus.Pending) > 0,
            loaded.Total,
            loaded.Links));
    }

    private static async Task<IResult> Export(
        Guid scanId, string? status, string? scope, string? lang, string? delimiter, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryParseFilters(status, scope, out var onlyStatus, out var external, out var error))
        {
            return error!;
        }

        if (await LoadAsync(db, scanId, onlyStatus, external, null, cancellationToken) is not { } loaded)
        {
            return Results.NotFound();
        }

        var separator = delimiter switch
        {
            "comma" => ',',
            "semicolon" => ';',
            _ => lang is null or "en" ? ',' : ';',
        };
        var csv = new StringBuilder(IssueCsv.Row(CsvHeader, separator));
        foreach (var link in loaded.Links)
        {
            // A link without a page (its pages were removed) still gets its row.
            IEnumerable<ScanLinkOccurrenceDto?> occurrences = link.Occurrences.Count > 0 ? link.Occurrences : [null];
            foreach (var occurrence in occurrences)
            {
                csv.Append(IssueCsv.Row(
                    [
                        link.Url,
                        link.External ? "yes" : "no",
                        Camel(link.Status.ToString()),
                        link.Problem is { } problem ? Camel(problem.ToString()) : string.Empty,
                        link.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        link.Redirects.ToString(CultureInfo.InvariantCulture),
                        link.FinalUrl ?? string.Empty,
                        link.Criterion ?? string.Empty,
                        occurrence?.PageUrl ?? string.Empty,
                        occurrence?.Text ?? string.Empty,
                        occurrence is null ? string.Empty : occurrence.SkipLink ? "yes" : "no",
                    ],
                    separator));
            }
        }

        // The byte order mark tells spreadsheets the file is UTF-8.
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        return Results.File(bytes, IssueCsv.ContentType, $"links-{scanId:N}.csv");

        static string Camel(string value) => char.ToLowerInvariant(value[0]) + value[1..];
    }
}
