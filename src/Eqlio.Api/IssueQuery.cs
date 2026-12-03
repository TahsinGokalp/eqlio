using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Eqlio.Api;

/// <summary>How an issue list is sorted.</summary>
public enum IssueSort
{
    /// <summary>Most affected pages first.</summary>
    Pages,

    /// <summary>Most severe first (descending: critical before minor).</summary>
    Impact,

    /// <summary>Most occurrences first.</summary>
    Occurrences,

    /// <summary>By rule id, A to Z.</summary>
    Rule,

    /// <summary>Found first most recently first.</summary>
    FirstSeen,

    /// <summary>Found last most recently first.</summary>
    LastSeen,
}

/// <summary>
/// The filters, sort order and page of an issue list, read from the query string. Every filter takes one or more
/// values (repeated, or separated by commas); an issue matches a filter when it matches any of its values, and it is
/// listed when it matches every filter given.
/// </summary>
/// <param name="Impacts">Severities: <c>critical</c>, <c>serious</c>, <c>moderate</c>, <c>minor</c>. Matches the most severe occurrence shown.</param>
/// <param name="Criteria">Success criterion numbers, for example <c>1.4.3</c>.</param>
/// <param name="Levels">WCAG levels of a criterion the rule checks: <c>A</c>, <c>AA</c>, <c>AAA</c>.</param>
/// <param name="Url">Part of a page address, case-insensitive; only occurrences on matching pages are counted.</param>
/// <param name="Viewports">Screen sizes; only occurrences found at them are counted.</param>
/// <param name="Kinds">Finding types: <c>violation</c>, <c>needsReview</c>.</param>
/// <param name="Statuses">Issue statuses: <c>open</c>, <c>fixed</c>, <c>ignored</c>, <c>falsePositive</c>.</param>
/// <param name="Reviews">Review decisions: <c>pending</c> (none yet), <c>later</c>, <c>notProblem</c>, <c>problem</c>.</param>
public sealed record IssueQuery(
    IReadOnlyList<string> Impacts,
    IReadOnlyList<string> Criteria,
    IReadOnlyList<string> Levels,
    string? Url,
    IReadOnlyList<string> Viewports,
    IReadOnlyList<ScanIssueKind> Kinds,
    IReadOnlyList<IssueStatus> Statuses,
    IReadOnlyList<IssueReview?> Reviews,
    IssueSort Sort,
    bool Descending,
    int Page,
    int PageSize,
    string Language)
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;
    public const int MaxUrlLength = 500;

    public static readonly IReadOnlyList<string> ImpactOrder = ["critical", "serious", "moderate", "minor"];

    /// <summary>The status names the API uses, in the order of <see cref="IssueStatus"/>.</summary>
    public static readonly IReadOnlyList<string> StatusNames = ["open", "fixed", "ignored", "falsePositive"];

    /// <summary>The review decision names the API uses, in the order of <see cref="IssueReview"/>.</summary>
    public static readonly IReadOnlyList<string> ReviewNames = ["problem", "notProblem", "later"];

    /// <summary>The name of the review filter value for issues without a decision.</summary>
    public const string PendingReview = "pending";

    /// <summary>The review decision with this API name (<c>problem</c>, <c>notProblem</c>, <c>later</c>), or null.</summary>
    public static IssueReview? ParseReview(string? name)
    {
        for (var index = 0; index < ReviewNames.Count; index++)
        {
            if (string.Equals(ReviewNames[index], name, StringComparison.Ordinal))
            {
                return (IssueReview)index;
            }
        }

        return null;
    }

    /// <summary>The status with this API name (<c>open</c>, <c>fixed</c>, <c>ignored</c>, <c>falsePositive</c>), or null.</summary>
    public static IssueStatus? ParseStatus(string? name)
    {
        for (var index = 0; index < StatusNames.Count; index++)
        {
            if (string.Equals(StatusNames[index], name, StringComparison.Ordinal))
            {
                return (IssueStatus)index;
            }
        }

        return null;
    }

    /// <summary>Reads the query string; <paramref name="errors"/> names each parameter with a value it does not know.</summary>
    public static IssueQuery Parse(IQueryCollection query, out Dictionary<string, string[]> errors)
    {
        errors = [];

        var impacts = Values(query, "impact");
        Check(errors, "impact", impacts, ImpactOrder);

        var criteria = Values(query, "criterion");
        Check(errors, "criterion", criteria, [.. WcagCatalog.All.Select(c => c.Number)]);

        var levels = Values(query, "level");
        Check(errors, "level", levels, WcagCatalog.Levels);

        var viewports = Values(query, "viewport");
        Check(errors, "viewport", viewports, ProjectRules.Viewports);

        var kindNames = Values(query, "kind");
        Check(errors, "kind", kindNames, ["violation", "needsReview"]);
        var kinds = kindNames.Select(kind => kind == "violation" ? ScanIssueKind.Violation : ScanIssueKind.NeedsReview).ToList();

        var statusNames = Values(query, "status");
        Check(errors, "status", statusNames, StatusNames);
        var statuses = statusNames.Select(ParseStatus).OfType<IssueStatus>().ToList();

        var reviewNames = Values(query, "review");
        Check(errors, "review", reviewNames, [PendingReview, .. ReviewNames]);
        var reviews = reviewNames.Select(ParseReview).ToList();

        var url = query["url"].ToString().Trim();
        if (url.Length > MaxUrlLength)
        {
            errors["url"] = [$"Enter at most {MaxUrlLength} characters."];
        }

        var sort = IssueSort.Pages;
        var sortName = query["sort"].ToString();
        if (sortName.Length > 0 && (!Enum.TryParse(sortName, ignoreCase: true, out sort) || !Enum.IsDefined(sort) || int.TryParse(sortName, out _)))
        {
            errors["sort"] = ["Use pages, impact, occurrences, rule, firstSeen or lastSeen."];
        }

        var direction = query["dir"].ToString();
        if (direction.Length > 0 && direction is not ("asc" or "desc"))
        {
            errors["dir"] = ["Use asc or desc."];
        }

        // Rules read A to Z; severity, counts and dates read most severe, largest or newest first.
        var descending = direction.Length > 0 ? direction == "desc" : sort is not IssueSort.Rule;

        var page = Number(query, "page", 1, int.MaxValue, 1, errors);
        var pageSize = Number(query, "pageSize", 1, MaxPageSize, DefaultPageSize, errors);

        return new IssueQuery(
            impacts, criteria, levels, url.Length > 0 ? url : null, viewports, kinds, statuses, reviews, sort, descending, page, pageSize,
            CriterionDto.Language(query["lang"].ToString()));
    }

    /// <summary>The criterion numbers the criterion and level filters ask for, or null when neither is given.</summary>
    public IReadOnlyList<string>? CriterionNumbers()
    {
        if (Criteria.Count == 0 && Levels.Count == 0)
        {
            return null;
        }

        return
        [
            .. WcagCatalog.All
                .Where(c => Criteria.Count == 0 || Criteria.Contains(c.Number))
                .Where(c => Levels.Count == 0 || Levels.Contains(c.Level))
                .Select(c => c.Number),
        ];
    }

    /// <summary>
    /// Keeps the occurrences the filters on a single element ask for: its page, screen size, finding type and the
    /// criteria of its rule. Filters on the whole issue (its severity) are applied after grouping.
    /// </summary>
    public IQueryable<ScanIssue> FilterOccurrences(EqlioDbContext db, IQueryable<ScanIssue> occurrences)
    {
        if (Kinds.Count > 0)
        {
            var kinds = Kinds.ToArray();
            occurrences = occurrences.Where(o => kinds.Contains(o.Kind));
        }

        if (Viewports.Count > 0)
        {
            var viewports = Viewports.ToArray();
            occurrences = occurrences.Where(o => o.Viewports.Any(v => viewports.Contains(v)));
        }

        if (Url is not null)
        {
            var url = Url.ToLowerInvariant();
            occurrences = occurrences.Where(o => db.ScanPages.Any(p => p.Id == o.PageId && p.Url.ToLower().Contains(url)));
        }

        if (CriterionNumbers() is { } numbers)
        {
            var criteria = numbers.ToArray();
            // Findings stored before the rule catalog carry the engine's tags instead.
            var tags = numbers.Select(WcagCatalog.Find).OfType<WcagCriterion>().Select(c => c.Tag).ToArray();
            occurrences = occurrences.Where(o => o.EngineRule != null
                ? o.EngineRule.Criteria.Any(c => criteria.Contains(c))
                : o.Tags.Any(t => tags.Contains(t)));
        }

        return occurrences;
    }

    private static List<string> Values(IQueryCollection query, string name) =>
    [
        .. query[name]
            .SelectMany(value => (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal),
    ];

    private static void Check(Dictionary<string, string[]> errors, string name, List<string> values, IReadOnlyList<string> known)
    {
        var unknown = values.Where(value => !known.Contains(value)).ToList();
        if (unknown.Count > 0)
        {
            errors[name] = [$"Unknown value: {string.Join(", ", unknown)}."];
        }
    }

    private static int Number(IQueryCollection query, string name, int min, int max, int fallback, Dictionary<string, string[]> errors)
    {
        StringValues raw = query[name];
        if (StringValues.IsNullOrEmpty(raw))
        {
            return fallback;
        }

        if (int.TryParse(raw.ToString(), out var value) && value >= min && value <= max)
        {
            return value;
        }

        errors[name] = [$"Enter a whole number from {min} to {max}."];
        return fallback;
    }
}
