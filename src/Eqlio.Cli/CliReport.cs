using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Eqlio.Scanner.Standalone;

namespace Eqlio.Cli;

/// <summary>What the command line reports: the same shape whether the pages were checked here or on a server.</summary>
internal sealed record CliReport
{
    public string Format { get; init; } = "eqlio-cli-scan";

    public int Version { get; init; } = 1;

    /// <summary><c>local</c> or <c>server</c>.</summary>
    public required string Source { get; init; }

    /// <summary>The directory that was served and checked, as given; its pages' addresses are then paths in it.</summary>
    public string? Directory { get; init; }

    public string? Url { get; init; }

    public string? Sitemap { get; init; }

    public string? Server { get; init; }

    public Guid? ProjectId { get; init; }

    public Guid? ScanId { get; init; }

    public string? ScanStatus { get; init; }

    public string? EngineVersion { get; init; }

    public string? WcagVersion { get; init; }

    public string? WcagLevel { get; init; }

    public IReadOnlyList<string> Viewports { get; init; } = [];

    public required string Language { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset FinishedAt { get; init; }

    /// <summary>The <c>--fail-on</c> severity; null when failures never change the exit code.</summary>
    public string? FailOn { get; init; }

    public bool Failed { get; init; }

    /// <summary>Set when a baseline was given: how many failures are new, known and no longer found.</summary>
    public CliBaseline? Baseline { get; init; }

    public required CliSummary Summary { get; init; }

    public IReadOnlyList<CliIssue> Issues { get; init; } = [];

    /// <summary>The pages and what happened to each; for a server scan, empty (the server lists them).</summary>
    public IReadOnlyList<CliPage> Pages { get; init; } = [];

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // The file is read by tools and people, not embedded in a page: keep <, > and non-ASCII letters readable.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Whether a failure as severe as <paramref name="failOn"/> or worse was found.</summary>
    public static bool Exceeds(IEnumerable<CliIssue> issues, string? failOn) =>
        failOn is not null && issues.Any(issue =>
            issue.Kind == ScanIssueKind.Violation && StandaloneScan.ImpactRank(issue.Impact) <= StandaloneScan.ImpactRank(failOn));

    public static CliSummary Summarize(IReadOnlyList<CliIssue> issues, int pagesChecked, int pagesNotChecked, bool limitReached) => new(
        issues.Count(i => i.Kind == ScanIssueKind.Violation),
        issues.Count(i => i.Kind == ScanIssueKind.NeedsReview),
        CliParser.Severities.ToDictionary(
            severity => severity,
            severity => issues.Count(i => i.Kind == ScanIssueKind.Violation && i.Impact == severity)),
        pagesChecked,
        pagesNotChecked,
        limitReached);

    /// <summary>Groups a local scan's findings into issues: one per element and rule, with the pages it is on.</summary>
    public static CliReport FromLocal(
        StandaloneScanResult result, ScanCommandOptions options, DateTimeOffset started, DateTimeOffset finished)
    {
        // A served directory's pages are shown as paths in it, without the temporary server's address.
        var display = options.DisplayUrl ?? (url => url);
        var issues = result.Pages
            .SelectMany(page => page.Findings.Select(finding => (page, finding)))
            .GroupBy(pair => (pair.finding.Kind, Key: pair.finding.Fingerprint ?? $"{pair.finding.RuleId}|{pair.finding.Selector}"))
            .Select(group =>
            {
                var (firstPage, first) = group.First();
                result.Rules.TryGetValue(first.RuleId, out var rule);
                return new CliIssue
                {
                    Kind = first.Kind,
                    RuleId = first.RuleId,
                    Impact = group.Select(pair => pair.finding.Impact).MinBy(StandaloneScan.ImpactRank)!,
                    Help = RuleTexts.Help(options.Language, first.RuleId, first.Help).Text,
                    HelpUrl = first.HelpUrl,
                    BestPractice = rule?.BestPractice ?? false,
                    Criteria = Criteria(rule?.Criteria ?? [], options.Language),
                    Viewports = [.. Eqlio.Core.Projects.ProjectRules.OrderViewports(group.SelectMany(pair => pair.finding.Viewports))],
                    OccurrenceCount = group.Count(),
                    Pages = [.. group.Select(pair => display(pair.page.Url)).Distinct().Order(StringComparer.Ordinal)],
                    Example = new CliExample(display(firstPage.Url), first.Selector, first.Html),
                    Fingerprint = first.Fingerprint,
                };
            })
            .OrderBy(issue => issue.Kind)
            .ThenBy(issue => StandaloneScan.ImpactRank(issue.Impact))
            .ThenByDescending(issue => issue.Pages.Count)
            .ThenBy(issue => issue.RuleId, StringComparer.Ordinal)
            .ToList();

        var pages = result.Pages.Select(page => new CliPage(
            display(page.Url),
            page.Status,
            page.Reason,
            page.Problem,
            page.HttpStatus,
            page.FinalUrl is { } final && final != page.Url ? display(final) : null,
            page.Title,
            page.CheckedViewports,
            page.Findings.Count(f => f.Kind == ScanIssueKind.Violation),
            page.Findings.Count(f => f.Kind == ScanIssueKind.NeedsReview))).ToList();

        var checkedCount = pages.Count(p => p.Status == ScanPageStatus.Completed);
        return new CliReport
        {
            Source = "local",
            Directory = options.ServeDirectory,
            Url = options.Url is { } url ? display(url.AbsoluteUri) : null,
            Sitemap = options.Sitemap is { } sitemap ? display(sitemap.AbsoluteUri) : null,
            EngineVersion = result.EngineVersion,
            WcagVersion = options.WcagVersion,
            WcagLevel = options.WcagLevel,
            Viewports = [.. Eqlio.Core.Projects.ProjectRules.OrderViewports(options.Viewports)],
            Language = options.Language,
            StartedAt = started,
            FinishedAt = finished,
            FailOn = options.FailOn,
            Failed = Exceeds(issues, options.FailOn),
            Summary = Summarize(issues, checkedCount, pages.Count - checkedCount, result.LimitReached),
            Issues = issues,
            Pages = pages,
        };
    }

    public static IReadOnlyList<CliCriterion> Criteria(IEnumerable<string> numbers, string language) =>
    [
        .. numbers
            .Select(WcagCatalog.Find)
            .OfType<WcagCriterion>()
            .Select(criterion => new CliCriterion(criterion.Number, criterion.Name(language), criterion.Level)),
    ];
}

internal sealed record CliSummary(
    int Failures,
    int NeedsReview,
    IReadOnlyDictionary<string, int> FailuresBySeverity,
    int PagesChecked,
    int PagesNotChecked,
    bool LimitReached);

internal sealed record CliIssue
{
    public ScanIssueKind Kind { get; init; }

    public required string RuleId { get; init; }

    public required string Impact { get; init; }

    public required string Help { get; init; }

    public string? HelpUrl { get; init; }

    public bool BestPractice { get; init; }

    public IReadOnlyList<CliCriterion> Criteria { get; init; } = [];

    public IReadOnlyList<string> Viewports { get; init; } = [];

    public int OccurrenceCount { get; init; }

    public IReadOnlyList<string> Pages { get; init; } = [];

    public CliExample? Example { get; init; }

    /// <summary>The issue fingerprint a baseline matches failures by.</summary>
    public string? Fingerprint { get; init; }

    /// <summary>With a baseline: true when the baseline does not list this issue.</summary>
    public bool? New { get; init; }
}

internal sealed record CliCriterion(string Number, string Name, string Level);

internal sealed record CliExample(string? PageUrl, string? Selector, string? Html);

internal sealed record CliPage(
    string Url,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    string? Problem,
    int? HttpStatus,
    string? FinalUrl,
    string? Title,
    IReadOnlyList<string> Viewports,
    int Failures,
    int NeedsReview);
