using Eqlio.Core.Audits.Europe;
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

    /// <summary>Highest priority first (see <c>Eqlio.Core.Issues.IssuePriority</c>); the default.</summary>
    Priority,
}

/// <summary>
/// The filters, sort order and page of an issue list, read from the query string. Every filter takes one or more
/// values (repeated, or separated by commas); an issue matches a filter when it matches any of its values, and it is
/// listed when it matches every filter given.
/// </summary>
/// <param name="Impacts">Severities: <c>critical</c>, <c>serious</c>, <c>moderate</c>, <c>minor</c>. Matches the most severe occurrence shown.</param>
/// <param name="Criteria">Success criterion numbers, for example <c>1.4.3</c>.</param>
/// <param name="Levels">
/// WCAG conformance levels, cumulative as in WCAG: <c>A</c> is level A, <c>AA</c> is levels A and AA, <c>AAA</c> is all
/// three. Matches a rule that checks a criterion of those levels; with several values the highest counts.
/// </param>
/// <param name="Url">Part of a page address, case-insensitive; only occurrences on matching pages are counted.</param>
/// <param name="Viewports">Screen sizes; only occurrences found at them are counted.</param>
/// <param name="Kinds">Finding types: <c>violation</c>, <c>needsReview</c>. Without a value, violations only.</param>
/// <param name="Statuses">Issue statuses: <c>open</c>, <c>fixed</c>, <c>ignored</c>, <c>falsePositive</c>.</param>
/// <param name="Reviews">Review decisions: <c>pending</c> (none yet), <c>later</c>, <c>notProblem</c>, <c>problem</c>.</param>
/// <param name="Shared">
/// <c>true</c>: issues found on two or more pages of the list's scope (a shared header, footer or component);
/// <c>false</c>: issues found on one page only; null: both.
/// </param>
/// <param name="Element">Part of an element's selector or HTML, case-insensitive; only matching occurrences are counted.</param>
/// <param name="Changes">
/// Changes since the scan before (see <see cref="ScanComparison"/>): <c>new</c>, <c>reopened</c>, <c>recurring</c>.
/// Matches an issue by what the scan that found the occurrence stored; scans without a stored comparison match none.
/// </param>
/// <param name="AssigneeId">Issues assigned to this person (<c>assignee=me</c> or a user's id); null: anyone.</param>
/// <param name="Unassigned">Issues assigned to nobody (<c>assignee=none</c>).</param>
/// <param name="Clauses">
/// EN 301 549 clauses (<c>clause</c>), for example <c>9.1.4.3</c>: a clause of chapter 9 matches the WCAG criterion it
/// requires; a clause checked by hand matches the issues recorded from it in an audit.
/// </param>
/// <param name="Rgaa">
/// RGAA criteria (<c>rgaa</c>), for example <c>1.1</c>: matches findings whose rule names one of the criterion's tests,
/// and issues recorded from the criterion in an audit under the RGAA.
/// </param>
/// <param name="Modes">
/// Modes (<c>mode</c>): <c>default</c>, <c>dark</c>, <c>reduced-motion</c>, <c>forced-colors</c>; only occurrences found
/// in them are counted (<c>docs/display-modes.md</c>).
/// </param>
public sealed record IssueQuery(
    IReadOnlyList<string> Impacts,
    IReadOnlyList<string> Criteria,
    IReadOnlyList<string> Levels,
    string? Url,
    IReadOnlyList<string> Viewports,
    IReadOnlyList<ScanIssueKind> Kinds,
    IReadOnlyList<IssueStatus> Statuses,
    IReadOnlyList<IssueReview?> Reviews,
    bool? Shared,
    string? Element,
    IReadOnlyList<ScanChangeKind> Changes,
    IssueSort Sort,
    bool Descending,
    int Page,
    int PageSize,
    string Language,
    Guid? AssigneeId = null,
    bool Unassigned = false,
    IReadOnlyList<string>? Clauses = null,
    IReadOnlyList<string>? Modes = null,
    IReadOnlyList<string>? Rgaa = null)
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;
    public const int MaxUrlLength = 500;

    public static readonly IReadOnlyList<string> ImpactOrder = ["critical", "serious", "moderate", "minor"];

    /// <summary>The status names the API uses, in the order of <see cref="IssueStatus"/>.</summary>
    public static readonly IReadOnlyList<string> StatusNames = ["open", "fixed", "ignored", "falsePositive"];

    /// <summary>The change names the issue list filters by; fixed issues are not in a scan's findings, so not here.</summary>
    public static readonly IReadOnlyList<string> ChangeNames = ["new", "reopened", "recurring"];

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
    /// <param name="currentUser">The signed-in user, whom <c>assignee=me</c> stands for.</param>
    public static IssueQuery Parse(IQueryCollection query, out Dictionary<string, string[]> errors, Guid? currentUser = null)
    {
        errors = [];

        Guid? assigneeId = null;
        var unassigned = false;
        var assigneeName = query["assignee"].ToString();
        if (assigneeName == "me" && currentUser is { } me)
        {
            assigneeId = me;
        }
        else if (assigneeName == "none")
        {
            unassigned = true;
        }
        else if (Guid.TryParse(assigneeName, out var assignee))
        {
            assigneeId = assignee;
        }
        else if (assigneeName.Length > 0)
        {
            errors["assignee"] = ["Use me, none or a user's id."];
        }

        var impacts = Values(query, "impact");
        Check(errors, "impact", impacts, ImpactOrder);

        var criteria = Values(query, "criterion");
        Check(errors, "criterion", criteria, [.. WcagCatalog.All.Select(c => c.Number)]);

        var levels = Values(query, "level");
        Check(errors, "level", levels, WcagCatalog.Levels);

        var clauses = Values(query, "clause");
        Check(errors, "clause", clauses, [.. En301549.WebClauses, .. En301549.ManualClauses]);

        var rgaa = Values(query, "rgaa");
        Check(errors, "rgaa", rgaa, [.. Eqlio.Core.Audits.France.Rgaa.Criteria.Select(c => c.Number)]);

        var viewports = Values(query, "viewport");
        Check(errors, "viewport", viewports, ProjectRules.Viewports);

        var modes = Values(query, "mode");
        Check(errors, "mode", modes, ProjectRules.Modes);

        var kindNames = Values(query, "kind");
        Check(errors, "kind", kindNames, ["violation", "needsReview"]);
        // Without a finding type the list holds failures, as the interface's issue list does; results to review are asked for.
        var kinds = kindNames.Count == 0
            ? [ScanIssueKind.Violation]
            : kindNames.Select(kind => kind == "violation" ? ScanIssueKind.Violation : ScanIssueKind.NeedsReview).ToList();

        var statusNames = Values(query, "status");
        Check(errors, "status", statusNames, StatusNames);
        var statuses = statusNames.Select(ParseStatus).OfType<IssueStatus>().ToList();

        var reviewNames = Values(query, "review");
        Check(errors, "review", reviewNames, [PendingReview, .. ReviewNames]);
        var reviews = reviewNames.Select(ParseReview).ToList();

        var changeNames = Values(query, "change");
        Check(errors, "change", changeNames, ChangeNames);
        var changes = changeNames
            .Select(name => name switch
            {
                "new" => ScanChangeKind.New,
                "reopened" => ScanChangeKind.Reopened,
                _ => ScanChangeKind.Recurring,
            })
            .ToList();

        var url = query["url"].ToString().Trim();
        if (url.Length > MaxUrlLength)
        {
            errors["url"] = [$"Enter at most {MaxUrlLength} characters."];
        }

        var element = query["element"].ToString().Trim();
        if (element.Length > MaxUrlLength)
        {
            errors["element"] = [$"Enter at most {MaxUrlLength} characters."];
        }

        bool? shared = null;
        var sharedName = query["shared"].ToString();
        if (sharedName.Length > 0)
        {
            if (sharedName is "true" or "false")
            {
                shared = sharedName == "true";
            }
            else
            {
                errors["shared"] = ["Use true or false."];
            }
        }

        var sort = IssueSort.Priority;
        var sortName = query["sort"].ToString();
        if (sortName.Length > 0 && (!Enum.TryParse(sortName, ignoreCase: true, out sort) || !Enum.IsDefined(sort) || int.TryParse(sortName, out _)))
        {
            errors["sort"] = ["Use priority, pages, impact, occurrences, rule, firstSeen or lastSeen."];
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
            impacts, criteria, levels, url.Length > 0 ? url : null, viewports, kinds, statuses, reviews, shared,
            element.Length > 0 ? element : null, changes, sort, descending, page, pageSize,
            CriterionDto.Language(query["lang"].ToString()), assigneeId, unassigned, clauses, modes, rgaa.Count > 0 ? rgaa : null);
    }

    /// <summary>The RGAA criteria the filter asks for, as an audit addresses them (<c>RGAA-1.1</c>).</summary>
    public IReadOnlyList<string> RgaaKeys() => [.. (Rgaa ?? []).Select(n => Eqlio.Core.Audits.France.Rgaa.KeyPrefix + n)];

    /// <summary>The engine tags of every test of the RGAA criteria the filter asks for.</summary>
    public string[] RgaaTags() =>
        [.. RgaaKeys().Select(Eqlio.Core.Audits.France.Rgaa.Find).OfType<Eqlio.Core.Audits.France.RgaaCriterion>().SelectMany(Eqlio.Core.Audits.France.Rgaa.EngineTags)];

    /// <summary>
    /// The EN 301 549 clauses checked by hand the clause filter asks for; issues recorded from them match. Empty when a
    /// criterion or level filter is given too, which such a clause cannot meet.
    /// </summary>
    public IReadOnlyList<string> ManualClauseNumbers() =>
        Criteria.Count > 0 || Levels.Count > 0 ? [] : [.. (Clauses ?? []).Where(c => En301549.CriterionFor(c) is null)];

    /// <summary>The criterion numbers the criterion, level and clause filters ask for, or null when none is given.</summary>
    public IReadOnlyList<string>? CriterionNumbers()
    {
        var clauses = Clauses ?? [];
        if (Criteria.Count == 0 && Levels.Count == 0 && clauses.Count == 0)
        {
            return null;
        }

        var fromClauses = clauses.Select(En301549.CriterionFor).OfType<string>().ToHashSet(StringComparer.Ordinal);

        // Levels are cumulative: AA is A and AA.
        var highest = Levels.Count == 0 ? WcagCatalog.Levels.Count - 1 : Levels.Max(Rank);
        return
        [
            .. WcagCatalog.All
                .Where(c => Criteria.Count == 0 || Criteria.Contains(c.Number))
                .Where(c => clauses.Count == 0 || fromClauses.Contains(c.Number))
                .Where(c => Rank(c.Level) <= highest)
                .Select(c => c.Number),
        ];
    }

    /// <summary>
    /// Keeps the occurrences the filters on a single element ask for: its page, screen size, finding type, selector or
    /// markup and the criteria of its rule, and whether its issue is on several pages of <paramref name="occurrences"/>
    /// (the list's scope). Filters on the whole issue (its severity) are applied after grouping.
    /// </summary>
    public IQueryable<ScanIssue> FilterOccurrences(EqlioDbContext db, IQueryable<ScanIssue> occurrences)
    {
        if (Shared is { } shared)
        {
            // Counted in the whole scope, before the other filters: an element of a shared header stays shared when
            // the list is narrowed to one page.
            var sharedIds = occurrences
                .GroupBy(o => o.IssueId)
                .Where(g => g.Select(o => o.PageId).Distinct().Count() >= 2)
                .Select(g => g.Key);
            occurrences = shared
                ? occurrences.Where(o => sharedIds.Contains(o.IssueId))
                : occurrences.Where(o => !sharedIds.Contains(o.IssueId));
        }

        if (Changes.Count > 0)
        {
            var changes = Changes.ToArray();
            occurrences = occurrences.Where(o => db.ScanChanges.Any(c =>
                c.ScanId == o.ScanId && c.IssueId == o.IssueId && changes.Contains(c.Kind)));
        }

        if (Element is not null)
        {
            var element = Element.ToLowerInvariant();
            occurrences = occurrences.Where(o =>
                (o.Selector != null && o.Selector.ToLower().Contains(element)) || (o.Html != null && o.Html.ToLower().Contains(element)));
        }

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

        if (Modes is { Count: > 0 })
        {
            var modes = Modes.ToArray();
            occurrences = occurrences.Where(o => o.Modes.Any(m => modes.Contains(m)));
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

        if (Rgaa is { Count: > 0 })
        {
            var rgaaTags = RgaaTags();
            occurrences = occurrences.Where(o => o.EngineRule != null
                ? o.EngineRule.Tags.Any(t => rgaaTags.Contains(t))
                : o.Tags.Any(t => rgaaTags.Contains(t)));
        }

        return occurrences;
    }

    private static int Rank(string level)
    {
        for (var index = 0; index < WcagCatalog.Levels.Count; index++)
        {
            if (string.Equals(WcagCatalog.Levels[index], level, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return int.MaxValue;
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
