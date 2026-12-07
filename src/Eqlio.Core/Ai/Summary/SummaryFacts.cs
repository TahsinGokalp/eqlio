using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Ai.Summary;

/// <summary>
/// Everything the model is told about a scan: counts, rule and criterion names, the issues' priorities and the
/// comparison with the scan before. Nothing taken from the site itself: no markup, selectors, addresses, page titles
/// or text, and not the project's name. Names are in the summary's language so the model need not translate them.
/// </summary>
public sealed record SummaryFacts
{
    /// <summary>Issues listed as the most important ones, by priority.</summary>
    public const int ImportantIssues = 8;

    /// <summary>Fixes listed as the ones that raise the score most.</summary>
    public const int BestFixes = 3;

    public required string WcagVersion { get; init; }

    public required string WcagLevel { get; init; }

    /// <summary><c>page</c>, <c>site</c> or <c>flow</c>.</summary>
    public required string Scope { get; init; }

    public int PagesFound { get; init; }

    public int PagesChecked { get; init; }

    public int PagesNotChecked { get; init; }

    /// <summary>The scan stopped at the project's page limit.</summary>
    public bool PageLimitReached { get; init; }

    /// <summary>0 to 100; null when no page was checked.</summary>
    public int? Score { get; init; }

    /// <summary>Failures of rules that check a success criterion; the score counts them.</summary>
    public int Issues { get; init; }

    public int Critical { get; init; }

    public int Serious { get; init; }

    public int Moderate { get; init; }

    public int Minor { get; init; }

    /// <summary>Failures of best-practice rules, which no criterion requires; not in the score.</summary>
    public int BestPracticeIssues { get; init; }

    /// <summary>Results the rule engine could not decide on, which a person has to check.</summary>
    public int NeedsReview { get; init; }

    /// <summary>Success criteria of the version and level that no rule checks; a person has to check them.</summary>
    public int CriteriaOnlyCheckedByHand { get; init; }

    public required IReadOnlyList<SummaryIssue> MostImportantIssues { get; init; }

    public required IReadOnlyList<SummaryGroup> AffectedGroups { get; init; }

    public required IReadOnlyList<SummaryFix> FixesThatGainMost { get; init; }

    public required SummaryChanges ChangesSinceLastScan { get; init; }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>The facts as the JSON sent to the model and stored with the summary.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>
    /// Every number in the facts as text, the forms a summary may write it in: whole numbers, criterion numbers and
    /// the WCAG version. A summary's numbers are checked against this set (see <see cref="SummaryCheck"/>).
    /// </summary>
    public IReadOnlySet<string> Numbers()
    {
        var numbers = new HashSet<string>(StringComparer.Ordinal)
        {
            WcagVersion,
            // The score's scale, and the three fixes the summary is asked for.
            "100",
            BestFixes.ToString(CultureInfo.InvariantCulture),
        };

        void Add(int? value)
        {
            if (value is { } number)
            {
                numbers.Add(Math.Abs(number).ToString(CultureInfo.InvariantCulture));
            }
        }

        Add(PagesFound);
        Add(PagesChecked);
        Add(PagesNotChecked);
        Add(Score);
        Add(Issues);
        Add(Critical);
        Add(Serious);
        Add(Moderate);
        Add(Minor);
        Add(BestPracticeIssues);
        Add(NeedsReview);
        Add(CriteriaOnlyCheckedByHand);
        foreach (var issue in MostImportantIssues)
        {
            Add(issue.Pages);
            Add(issue.Elements);
            Add(issue.Priority);
            foreach (var criterion in issue.Criteria)
            {
                numbers.Add(criterion.Number);
            }
        }

        foreach (var group in AffectedGroups)
        {
            Add(group.Issues);
            Add(group.Pages);
        }

        foreach (var fix in FixesThatGainMost)
        {
            Add(fix.Pages);
            Add(fix.Elements);
            Add(fix.ScoreAfterFix);
            Add(fix.ScoreGain);
            foreach (var criterion in fix.Criteria)
            {
                numbers.Add(criterion.Number);
            }
        }

        var changes = ChangesSinceLastScan;
        Add(changes.PagesComparedInBoth);
        Add(changes.New);
        Add(changes.BackAgain);
        Add(changes.Fixed);
        Add(changes.StillThere);
        Add(changes.EarlierScore);
        Add(changes.ScoreChange);
        return numbers;
    }

    /// <summary>The facts of a scan, from its report data (read in summary detail, so without any element).</summary>
    /// <param name="earlierScore">The score of the scan compared with, when there is one.</param>
    /// <param name="important">The project's important pages, which raise an issue's priority.</param>
    public static SummaryFacts From(ReportData data, int? earlierScore, ImportantPages important, string language)
    {
        var checkedPages = data.CheckedPageCount;
        var ranked = data.Issues
            .Select(issue => (Issue: issue, Priority: IssuePriority.Compute(new IssuePriorityInput(
                issue.Impact.ToString().ToLowerInvariant(),
                issue.PageUrls.Count,
                checkedPages,
                issue.Criteria,
                issue.PageUrls.Any(important.IsMatch)))))
            .OrderByDescending(r => r.Priority.Score)
            .ThenBy(r => r.Issue.RuleId, StringComparer.Ordinal)
            .ToList();

        var groups = UserGroups.All
            .Select(group =>
            {
                var hit = ranked.Where(r => r.Priority.Groups.Contains(group)).ToList();
                return new SummaryGroup(
                    SummaryPrompt.GroupName(group, language),
                    hit.Count,
                    hit.SelectMany(r => r.Issue.PageUrls).Distinct(StringComparer.Ordinal).Count());
            })
            .Where(group => group.Issues > 0)
            .OrderByDescending(group => group.Pages)
            .ThenByDescending(group => group.Issues)
            .ToList();

        // The score each fix would leave, the other issues staying as they are.
        // Issues of rules that check only level AAA criteria do not count in the score.
        var scored = data.Issues.Select(issue => ScoreQuery.IsAaaOnly([.. issue.Criteria])
            ? (ScoredIssue?)null
            : new ScoredIssue(issue.Impact.ToString().ToLowerInvariant(), issue.PageUrls.Count)).ToList();
        var fixes = data.Score.Value is { } score
            ? data.Issues
                .Select((issue, index) =>
                {
                    var after = AccessibilityScore.Compute(
                        checkedPages, scored.Where((s, i) => i != index && s is not null).Select(s => s!.Value)) ?? score;
                    return new SummaryFix(
                        Name(issue, language),
                        SummaryPrompt.SeverityName(issue.Impact, language),
                        Criteria(issue, language),
                        issue.PageUrls.Count,
                        issue.Occurrences,
                        after,
                        after - score);
                })
                .Where(fix => fix.ScoreGain > 0)
                .OrderByDescending(fix => fix.ScoreGain)
                .ThenByDescending(fix => fix.Pages)
                .ThenBy(fix => fix.Name, StringComparer.Ordinal)
                .Take(BestFixes)
                .ToList()
            : [];

        var changes = data.Changes is { Compared: true } c
            ? new SummaryChanges(
                true, c.CommonPageCount, c.New, c.Reopened, c.Fixed, c.Recurring, earlierScore,
                earlierScore is { } before && data.Score.Value is { } now ? now - before : null)
            : new SummaryChanges(false, 0, 0, 0, 0, 0, null, null);

        var counts = data.Score.Issues;
        return new SummaryFacts
        {
            WcagVersion = data.WcagVersion,
            WcagLevel = data.WcagLevel,
            Scope = data.Mode switch
            {
                ScanMode.Site => "site",
                ScanMode.Flow => "flow",
                _ => "page",
            },
            PagesFound = data.Pages.Count,
            PagesChecked = checkedPages,
            PagesNotChecked = data.Pages.Count - checkedPages,
            PageLimitReached = data.LimitReached,
            Score = data.Score.Value,
            Issues = data.Issues.Count,
            Critical = counts.Critical,
            Serious = counts.Serious,
            Moderate = counts.Moderate,
            Minor = counts.Minor,
            BestPracticeIssues = data.BestPractices.Count,
            NeedsReview = data.NeedsReviewCount,
            CriteriaOnlyCheckedByHand = data.ManualCriteria.Count,
            MostImportantIssues = [.. ranked.Take(ImportantIssues).Select(r => new SummaryIssue(
                Name(r.Issue, language),
                SummaryPrompt.SeverityName(r.Issue.Impact, language),
                Criteria(r.Issue, language),
                r.Issue.PageUrls.Count,
                r.Issue.Occurrences,
                r.Priority.Value,
                r.Priority.Shared,
                r.Priority.Important,
                [.. r.Priority.Groups.Select(g => SummaryPrompt.GroupName(g, language))]))],
            AffectedGroups = groups,
            FixesThatGainMost = fixes,
            ChangesSinceLastScan = changes,
        };
    }

    private static string Name(ReportIssue issue, string language) => RuleTexts.Help(language, issue.RuleId, issue.Help).Text;

    private static IReadOnlyList<SummaryCriterion> Criteria(ReportIssue issue, string language) =>
    [
        .. issue.Criteria
            .Select(WcagCatalog.Find)
            .OfType<WcagCriterion>()
            .Select(c => new SummaryCriterion(c.Number, c.Name(language), c.Level)),
    ];
}

/// <param name="Name">The rule's summary in the summary's language.</param>
/// <param name="Pages">Checked pages it was found on.</param>
/// <param name="Elements">Elements found, counted once per page.</param>
/// <param name="Priority">Eqlio's priority (see <c>docs/issue-priority.md</c>); higher is more urgent.</param>
/// <param name="SharedComponent">Found on two or more pages, so one fix in a shared part of the site covers all of them.</param>
/// <param name="OnImportantPage">Found on a page the project marked as important.</param>
public sealed record SummaryIssue(
    string Name,
    string Severity,
    IReadOnlyList<SummaryCriterion> Criteria,
    int Pages,
    int Elements,
    int Priority,
    bool SharedComponent,
    bool OnImportantPage,
    IReadOnlyList<string> AffectedGroups);

public sealed record SummaryCriterion(string Number, string Name, string Level);

/// <param name="Issues">Issues that affect the group.</param>
/// <param name="Pages">Checked pages with at least one of them.</param>
public sealed record SummaryGroup(string Group, int Issues, int Pages);

/// <param name="ScoreAfterFix">The score once this issue is fixed everywhere, the others staying.</param>
/// <param name="ScoreGain">Points the score would rise by.</param>
public sealed record SummaryFix(
    string Name,
    string Severity,
    IReadOnlyList<SummaryCriterion> Criteria,
    int Pages,
    int Elements,
    int ScoreAfterFix,
    int ScoreGain);

/// <param name="Compared">Whether there was an earlier completed scan to compare with.</param>
/// <param name="PagesComparedInBoth">Pages both scans checked; only issues on them are compared.</param>
/// <param name="BackAgain">Found now, not by the scan before, but by an earlier one.</param>
/// <param name="ScoreChange">The score now minus the earlier score.</param>
public sealed record SummaryChanges(
    bool Compared,
    int PagesComparedInBoth,
    int New,
    int BackAgain,
    int Fixed,
    int StillThere,
    int? EarlierScore,
    int? ScoreChange);
