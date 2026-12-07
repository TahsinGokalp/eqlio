using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Standalone;

namespace Eqlio.Cli;

/// <summary>
/// The failures a project has accepted for now: a scan with a baseline fails only on failures that are not in it.
/// Failures are matched by the issue fingerprint (<c>docs/issue-grouping.md</c>), the same way a server tells
/// whether a scan found an issue again.
/// </summary>
internal sealed record BaselineFile
{
    public const string FormatName = "eqlio-baseline";

    public string Format { get; init; } = FormatName;

    public int Version { get; init; } = 1;

    public IReadOnlyList<BaselineEntry> Issues { get; init; } = [];

    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The issue's fingerprint, or one computed from its rule and example when the source gave none.</summary>
    public static string FingerprintOf(CliIssue issue) =>
        issue.Fingerprint ?? IssueFingerprint.Compute(issue.RuleId, issue.Example?.Selector, issue.Example?.Html).Fingerprint;

    /// <summary>A baseline of the report's failures, ordered by fingerprint so that an unchanged site writes the same file.</summary>
    public static BaselineFile From(CliReport report) => new() { Issues = EntriesOf(report.Issues) };

    private static IReadOnlyList<BaselineEntry> EntriesOf(IEnumerable<CliIssue> issues) =>
    [
        .. issues
            .Where(issue => issue.Kind == ScanIssueKind.Violation)
            .Select(issue => new BaselineEntry(
                FingerprintOf(issue), issue.RuleId, issue.Impact, PathOf(issue.Example?.PageUrl), issue.Example?.Selector))
            .DistinctBy(entry => entry.Fingerprint)
            .OrderBy(entry => entry.Fingerprint, StringComparer.Ordinal),
    ];

    /// <summary>
    /// The page's path and query: a preview deployment or a served directory has another address on every run,
    /// and the file should not change with it.
    /// </summary>
    private static string? PathOf(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.PathAndQuery : url;

    /// <summary>
    /// A page path compared without <c>.html</c> and <c>index.html</c>: a served directory answers <c>/about</c> and
    /// <c>/about.html</c> with the same file, and a crawl and a scan of every file name it differently.
    /// </summary>
    private static string SamePage(string path)
    {
        var query = path.IndexOf('?', StringComparison.Ordinal);
        var (route, rest) = query < 0 ? (path, string.Empty) : (path[..query], path[query..]);
        if (route.EndsWith("/index.html", StringComparison.Ordinal))
        {
            route = route[..^"index.html".Length];
        }
        else if (route.EndsWith(".html", StringComparison.Ordinal))
        {
            route = route[..^".html".Length];
        }

        return route + rest;
    }

    public string Serialize() => JsonSerializer.Serialize(this, CliReport.JsonOptions);

    /// <summary>
    /// Reads a baseline file, or the JSON results of an earlier scan (<c>--json</c>), whose failures then form the
    /// baseline. Throws <see cref="CliException"/> when the file cannot be read.
    /// </summary>
    public static async Task<IReadOnlyList<BaselineEntry>> ReadAsync(string path, CancellationToken cancellationToken)
    {
        string text;
        try
        {
            text = await File.ReadAllTextAsync(path, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            throw new CliException($"The baseline {path} does not exist. Create it with --update-baseline.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new CliException($"The baseline {path} could not be read: {exception.Message}");
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            var format = root.TryGetProperty("format", out var f) ? f.GetString() : null;
            if (format == FormatName)
            {
                var file = root.Deserialize<BaselineFile>(ReadOptions)!;
                if (file.Version != 1)
                {
                    throw new CliException($"The baseline {path} has version {file.Version}, which this version of the tool cannot read.");
                }

                return file.Issues;
            }

            if (format == "eqlio-cli-scan")
            {
                var report = root.Deserialize<ReportIssues>(CliReport.JsonOptions)!;
                return EntriesOf(report.Issues);
            }
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new CliException($"The baseline {path} is not valid JSON: {exception.Message}");
        }

        throw new CliException($"The baseline {path} is neither a baseline file nor the JSON results of a scan.");
    }

    /// <summary>
    /// Marks each issue as new or known, counts the baseline's failures that were not found again, and lists those
    /// whose page was checked as fixed.
    /// </summary>
    public static CliReport Apply(CliReport report, IReadOnlyList<BaselineEntry> entries, string path, bool updated)
    {
        var known = entries.Select(entry => entry.Fingerprint).ToHashSet(StringComparer.Ordinal);
        var issues = report.Issues.Select(issue => issue with { New = !known.Contains(FingerprintOf(issue)) }).ToList();
        var failures = issues.Where(issue => issue.Kind == ScanIssueKind.Violation).ToList();
        var found = failures.Select(FingerprintOf).ToHashSet(StringComparer.Ordinal);
        var notFound = entries.Where(entry => !found.Contains(entry.Fingerprint)).DistinctBy(entry => entry.Fingerprint).ToList();

        // A failure is fixed when the page it was on was checked and it was not found there; one on a page this scan
        // did not check is only not found. A server scan does not list its pages, so there every one counts as fixed.
        var checkedPages = report.Pages
            .Where(page => page.Status == ScanPageStatus.Completed)
            .SelectMany(page => new[] { PathOf(page.Url), PathOf(page.FinalUrl) })
            .OfType<string>()
            .Select(SamePage)
            .ToHashSet(StringComparer.Ordinal);
        var fixedEntries = notFound
            .Where(entry => report.Source == "server" || entry.Page is null || checkedPages.Contains(SamePage(entry.Page)))
            .OrderBy(entry => StandaloneScan.ImpactRank(entry.Impact))
            .ThenBy(entry => entry.RuleId, StringComparer.Ordinal)
            .ThenBy(entry => entry.Page, StringComparer.Ordinal)
            .ToList();
        return report with
        {
            Issues = issues,
            Failed = !updated && CliReport.Exceeds(failures.Where(issue => issue.New == true), report.FailOn),
            Baseline = new CliBaseline(
                path,
                known.Count,
                failures.Count(issue => issue.New == true),
                failures.Count(issue => issue.New == false),
                notFound.Count,
                updated)
            {
                Fixed = fixedEntries,
            },
        };
    }

    private sealed record ReportIssues(IReadOnlyList<CliIssue> Issues);
}

/// <summary>
/// One accepted failure. Only the fingerprint is compared; the rest, with the page as a path, helps a person reading
/// the file.
/// </summary>
internal sealed record BaselineEntry(
    string Fingerprint,
    string RuleId,
    string Impact,
    [property: JsonPropertyName("page")] string? Page,
    string? Selector);

/// <summary>What the baseline did to a scan's result.</summary>
/// <param name="File">The baseline file.</param>
/// <param name="Known">Failures the baseline lists.</param>
/// <param name="NewFailures">Failures of this scan that are not in the baseline.</param>
/// <param name="KnownFailures">Failures of this scan that are in the baseline.</param>
/// <param name="NotFound">Failures in the baseline this scan did not find (fixed, or on pages it did not check).</param>
/// <param name="Updated">Whether the file was written with this scan's failures.</param>
internal sealed record CliBaseline(string File, int Known, int NewFailures, int KnownFailures, int NotFound, bool Updated)
{
    /// <summary>Failures in the baseline that were not found again on a page this scan checked.</summary>
    public IReadOnlyList<BaselineEntry> Fixed { get; init; } = [];
}
