using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api;

/// <summary>
/// The issue list, with the same filters and order, as a CSV or JSON download. The whole filtered list is written
/// (paging is ignored), a batch of issues at a time, straight to the response.
/// </summary>
public static partial class IssueEndpoints
{
    /// <summary>How many issues are read from the database and written at a time.</summary>
    public const int ExportBatchSize = 100;

    /// <summary>The query parameters of an export that are not filters of the list.</summary>
    private static readonly string[] ExportOptions = ["format", "delimiter", "page", "pageSize", "lang"];

    private static Task<IResult> ExportScanIssues(
        Guid id, HttpRequest request, EqlioDbContext db, IOptions<JsonOptions> json, CancellationToken cancellationToken) =>
        ExportAsync(
            request, db, json.Value.SerializerOptions, new IssueExportScope("scan", id),
            () => db.Scans.AnyAsync(scan => scan.Id == id, cancellationToken),
            db.ScanIssues.Where(o => o.ScanId == id && o.IssueId != null),
            null);

    private static Task<IResult> ExportProjectIssues(
        Guid id, HttpRequest request, EqlioDbContext db, IOptions<JsonOptions> json, CancellationToken cancellationToken) =>
        ExportAsync(
            request, db, json.Value.SerializerOptions, new IssueExportScope("project", id),
            () => db.Projects.AnyAsync(project => project.Id == id, cancellationToken),
            db.ScanIssues.Where(o => o.Issue != null && o.Issue.ProjectId == id && o.ScanId == o.Issue.LastScanId),
            id);

    private static async Task<IResult> ExportAsync(
        HttpRequest request, EqlioDbContext db, JsonSerializerOptions jsonOptions, IssueExportScope scope, Func<Task<bool>> exists,
        IQueryable<ScanIssue> occurrences, Guid? manualProject)
    {
        var query = IssueQuery.Parse(request.Query, out var errors, request.HttpContext.User.UserId());
        var format = request.Query["format"].ToString();
        if (format is not ("csv" or "json"))
        {
            errors["format"] = ["Use csv or json."];
        }

        var delimiterName = request.Query["delimiter"].ToString();
        if (delimiterName is not ("" or "comma" or "semicolon"))
        {
            errors["delimiter"] = ["Use comma or semicolon."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (!await exists())
        {
            return Results.NotFound();
        }

        var filters = request.Query
            .Where(pair => !ExportOptions.Contains(pair.Key, StringComparer.Ordinal))
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.Ordinal);
        var name = $"eqlio-issues-{DateTimeOffset.UtcNow:yyyy-MM-dd}.{format}";

        if (format == "json")
        {
            return new ExportFile(Results.Stream(
                stream => WriteJsonAsync(stream, db, occurrences, manualProject, query, scope, filters, jsonOptions, request.HttpContext.RequestAborted),
                IssueExportJson.ContentType,
                name));
        }

        // Spreadsheets set up for a language that writes decimals with a comma separate fields with semicolons.
        var delimiter = delimiterName switch
        {
            "comma" => ',',
            "semicolon" => ';',
            _ => query.Language == "en" ? ',' : ';',
        };
        return new ExportFile(Results.Stream(
            stream => WriteCsvAsync(stream, db, occurrences, manualProject, query, delimiter, request.HttpContext.RequestAborted),
            IssueCsv.ContentType,
            name));
    }

    private static async Task WriteJsonAsync(
        Stream stream, EqlioDbContext db, IQueryable<ScanIssue> scope, Guid? manualProject, IssueQuery query, IssueExportScope exportScope,
        IReadOnlyDictionary<string, string> filters, JsonSerializerOptions options, CancellationToken cancellationToken)
    {
        var filtered = query.FilterOccurrences(db, scope);
        var ids = await SortedIdsAsync(db, filtered, manualProject, query, cancellationToken);

        // The serializer flushes the writer after each issue; over a pipe that only hands the bytes on, and they are
        // written to the response, without blocking, when enough have gathered.
        var pipe = PipeWriter.Create(stream, new StreamPipeWriterOptions(leaveOpen: true));
        await using var writer = new Utf8JsonWriter(pipe);
        writer.WriteStartObject();
        writer.WriteString("format", IssueExportJson.Format);
        writer.WriteNumber("version", IssueExportJson.Version);
        writer.WriteString("exportedAt", DateTimeOffset.UtcNow);
        writer.WriteString("language", query.Language);
        writer.WritePropertyName("scope");
        JsonSerializer.Serialize(writer, exportScope, options);
        writer.WritePropertyName("filters");
        JsonSerializer.Serialize(writer, filters, options);
        writer.WriteNumber("total", ids.Count);
        writer.WriteStartArray("issues");

        await foreach (var issue in ExportRowsAsync(db, filtered, ids, query.Language, cancellationToken))
        {
            JsonSerializer.Serialize(writer, issue, options);
            if (pipe.UnflushedBytes > 64 * 1024)
            {
                await pipe.FlushAsync(cancellationToken);
            }
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
        await writer.FlushAsync(cancellationToken);
        await pipe.CompleteAsync();
    }

    private static async Task WriteCsvAsync(
        Stream stream, EqlioDbContext db, IQueryable<ScanIssue> scope, Guid? manualProject, IssueQuery query, char delimiter,
        CancellationToken cancellationToken)
    {
        var filtered = query.FilterOccurrences(db, scope);
        var ids = await SortedIdsAsync(db, filtered, manualProject, query, cancellationToken);

        // The byte order mark tells spreadsheets the file is UTF-8, so letters such as ş, ğ and ü read correctly.
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), 64 * 1024);
        await writer.WriteAsync(IssueCsv.Row(IssueCsv.Header, delimiter));
        await foreach (var issue in ExportRowsAsync(db, filtered, ids, query.Language, cancellationToken))
        {
            await writer.WriteAsync(IssueCsv.Row(IssueCsv.Cells(issue), delimiter));
        }

        await writer.FlushAsync(cancellationToken);
    }

    private static async Task<List<long>> SortedIdsAsync(
        EqlioDbContext db, IQueryable<ScanIssue> filtered, Guid? manualProject, IssueQuery query, CancellationToken cancellationToken)
    {
        var rows = WithManual(db, Rows(db, filtered, query), manualProject, query);
        if (query.Sort != IssueSort.Priority)
        {
            return await Sort(rows, query).Select(row => row.IssueId).ToListAsync(cancellationToken);
        }

        var all = await rows.ToListAsync(cancellationToken);
        return [.. ByPriority(all, await PrioritiesAsync(db, filtered, all, cancellationToken), query.Descending)];
    }

    /// <summary>The issues in <paramref name="ids"/>, in that order, read a batch at a time.</summary>
    private static async IAsyncEnumerable<IssueExportDto> ExportRowsAsync(
        EqlioDbContext db, IQueryable<ScanIssue> filtered, List<long> ids, string language,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var batch in ids.Chunk(ExportBatchSize))
        {
            var inBatch = filtered.Where(o => batch.Contains(o.IssueId!.Value));
            var light = await inBatch
                .Select(o => new { IssueId = o.IssueId!.Value, o.Id, o.Impact, o.Viewports, o.PageId })
                .ToListAsync(cancellationToken);
            var pages = await (
                    from o in inBatch
                    join p in db.ScanPages on o.PageId equals p.Id
                    select new { IssueId = o.IssueId!.Value, p.Url })
                .Distinct()
                .ToListAsync(cancellationToken);
            var firstIds = light.GroupBy(o => o.IssueId).Select(g => g.Min(o => o.Id)).ToArray();
            var firsts = await (
                    from o in db.ScanIssues
                    where firstIds.Contains(o.Id)
                    join p in db.ScanPages on o.PageId equals p.Id into joined
                    from page in joined.DefaultIfEmpty()
                    select new
                    {
                        IssueId = o.IssueId!.Value,
                        o.ScanId,
                        o.Kind,
                        o.RuleId,
                        o.Help,
                        o.HelpUrl,
                        o.Tags,
                        Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                        BestPractice = o.EngineRule == null ? (bool?)null : o.EngineRule.BestPractice,
                        o.Selector,
                        o.Html,
                        PageUrl = page == null ? null : page.Url,
                    })
                .ToDictionaryAsync(o => o.IssueId, cancellationToken);
            var issues = await db.Issues
                .AsNoTracking()
                .Where(i => batch.Contains(i.Id))
                .Select(i => new
                {
                    i.Id, i.FirstSeenAt, i.LastSeenAt, i.Status, i.ReopenedAt, i.Review, i.Note,
                    i.Source, i.RuleId, i.Title, i.Criterion, i.Impact, i.PageUrl, i.Selector, i.Fingerprint,
                })
                .ToDictionaryAsync(i => i.Id, cancellationToken);

            var lightById = light.ToLookup(o => o.IssueId);
            var pagesById = pages.ToLookup(p => p.IssueId, p => p.Url);
            foreach (var id in batch)
            {
                var issue = issues[id];
                if (issue.Source == IssueSource.Manual)
                {
                    yield return new IssueExportDto(
                        id,
                        null,
                        ScanIssueKind.Violation,
                        issue.RuleId,
                        issue.Impact ?? "serious",
                        issue.Title ?? string.Empty,
                        null,
                        false,
                        CriterionDto.For(issue.Criterion is null ? [] : [issue.Criterion], language),
                        [],
                        1,
                        issue.PageUrl is null ? [] : [issue.PageUrl],
                        issue.FirstSeenAt,
                        issue.LastSeenAt,
                        issue.Status,
                        issue.ReopenedAt,
                        issue.Review,
                        issue.Note,
                        new IssueExampleDto(issue.PageUrl, issue.Selector, null),
                        IssueSource.Manual,
                        issue.Fingerprint);
                    continue;
                }

                var first = firsts[id];
                var found = lightById[id].ToList();
                var numbers = first.Criteria ?? [.. first.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
                yield return new IssueExportDto(
                    id,
                    first.ScanId,
                    first.Kind,
                    first.RuleId,
                    found.Select(o => o.Impact).MinBy(ImpactRank)!,
                    first.Help,
                    first.HelpUrl,
                    first.BestPractice ?? first.Tags.Contains("best-practice"),
                    CriterionDto.For(numbers, language),
                    [.. found.SelectMany(o => o.Viewports).Distinct().Order(StringComparer.Ordinal)],
                    found.Count,
                    [.. pagesById[id].Order(StringComparer.Ordinal)],
                    issue.FirstSeenAt,
                    issue.LastSeenAt,
                    issue.Status,
                    issue.ReopenedAt,
                    issue.Review,
                    issue.Note,
                    new IssueExampleDto(first.PageUrl, first.Selector, first.Html),
                    Fingerprint: issue.Fingerprint);
            }
        }
    }

    /// <summary>A download built while it is sent; nothing in it may be shown inside the panel or cached.</summary>
    private sealed class ExportFile(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = "private, no-store";
            headers.XContentTypeOptions = "nosniff";
            return inner.ExecuteAsync(httpContext);
        }
    }
}

/// <summary>The list an export was taken from.</summary>
/// <param name="Type"><c>scan</c> or <c>project</c>.</param>
public record IssueExportScope(string Type, Guid Id);

/// <summary>One issue in an export; <c>docs/export.md</c> describes every field.</summary>
/// <param name="ScanId">The scan the issue's counts come from; empty for a manual issue.</param>
/// <param name="Source">scan, or manual for an issue recorded from a failed criterion of an audit.</param>
/// <param name="Fingerprint">What tells this issue from others across scans (<c>docs/issue-grouping.md</c>).</param>
public record IssueExportDto(
    long Id,
    Guid? ScanId,
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? HelpUrl,
    bool BestPractice,
    IReadOnlyList<CriterionDto> Criteria,
    IReadOnlyList<string> Viewports,
    int OccurrenceCount,
    IReadOnlyList<string> Pages,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    IssueStatus Status,
    DateTimeOffset? ReopenedAt,
    IssueReview? Review,
    string? Note,
    IssueExampleDto Example,
    IssueSource Source = IssueSource.Scan,
    string? Fingerprint = null)
{
    public int PageCount => Pages.Count;
}

/// <summary>The first element the issue was found on in the list's scope.</summary>
public record IssueExampleDto(string? PageUrl, string? Selector, string? Html);

public static class IssueExportJson
{
    public const string ContentType = "application/json; charset=utf-8";

    /// <summary>Names the kind of file, so a reader can tell it from other JSON.</summary>
    public const string Format = "eqlio-issues";

    /// <summary>Raised when a field is removed or changes meaning; new fields keep the version.</summary>
    public const int Version = 1;
}
