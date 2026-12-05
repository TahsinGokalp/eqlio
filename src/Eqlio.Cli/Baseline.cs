using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;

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
    public static BaselineFile From(CliReport report) => new()
    {
        Issues =
        [
            .. report.Issues
                .Where(issue => issue.Kind == ScanIssueKind.Violation)
                .Select(issue => new BaselineEntry(
                    FingerprintOf(issue), issue.RuleId, issue.Impact, PathOf(issue.Example?.PageUrl), issue.Example?.Selector))
                .DistinctBy(entry => entry.Fingerprint)
                .OrderBy(entry => entry.Fingerprint, StringComparer.Ordinal),
        ],
    };

    /// <summary>
    /// The page's path and query: a preview deployment or a served directory has another address on every run,
    /// and the file should not change with it.
    /// </summary>
    private static string? PathOf(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.PathAndQuery : url;

    public string Serialize() => JsonSerializer.Serialize(this, CliReport.JsonOptions);

    /// <summary>
    /// Reads a baseline file, or the JSON results of an earlier scan (<c>--json</c>), whose failures then form the
    /// baseline. Throws <see cref="CliException"/> when the file cannot be read.
    /// </summary>
    public static async Task<IReadOnlySet<string>> ReadAsync(string path, CancellationToken cancellationToken)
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

                return file.Issues.Select(entry => entry.Fingerprint).ToHashSet(StringComparer.Ordinal);
            }

            if (format == "eqlio-cli-scan")
            {
                var report = root.Deserialize<ReportIssues>(CliReport.JsonOptions)!;
                return report.Issues
                    .Where(issue => issue.Kind == ScanIssueKind.Violation)
                    .Select(FingerprintOf)
                    .ToHashSet(StringComparer.Ordinal);
            }
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new CliException($"The baseline {path} is not valid JSON: {exception.Message}");
        }

        throw new CliException($"The baseline {path} is neither a baseline file nor the JSON results of a scan.");
    }

    /// <summary>Marks each issue as new or known and counts the baseline's failures that were not found again.</summary>
    public static CliReport Apply(CliReport report, IReadOnlySet<string> known, string path, bool updated)
    {
        var issues = report.Issues.Select(issue => issue with { New = !known.Contains(FingerprintOf(issue)) }).ToList();
        var failures = issues.Where(issue => issue.Kind == ScanIssueKind.Violation).ToList();
        var found = failures.Select(FingerprintOf).ToHashSet(StringComparer.Ordinal);
        return report with
        {
            Issues = issues,
            Failed = !updated && CliReport.Exceeds(failures.Where(issue => issue.New == true), report.FailOn),
            Baseline = new CliBaseline(
                path,
                known.Count,
                failures.Count(issue => issue.New == true),
                failures.Count(issue => issue.New == false),
                known.Count(fingerprint => !found.Contains(fingerprint)),
                updated),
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
internal sealed record CliBaseline(string File, int Known, int NewFailures, int KnownFailures, int NotFound, bool Updated);
