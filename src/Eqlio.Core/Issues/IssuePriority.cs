using System.Collections.Frozen;
using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Issues;

/// <summary>
/// How soon an issue is worth fixing: from its severity, the share of checked pages it is on, whether one fix covers
/// several pages (a shared element), the WCAG level of its success criteria, the groups of users it affects and
/// whether it is on a page the project marked as important. No AI and no visitor data: the same input always gives
/// the same priority. See <c>docs/issue-priority.md</c>, which describes this formula; change both together and raise
/// <see cref="Version"/>.
/// </summary>
public static class IssuePriority
{
    /// <summary>The formula's version. Raise it whenever the formula, its weights or the user group table change.</summary>
    public const int Version = 1;

    /// <summary>The reach of an issue found on two or more pages gets this on top: one fix covers all of them.</summary>
    public const double SharedBonus = 2;

    /// <summary>The reach of an issue on every checked page gets this much on top of 1, in proportion to the share.</summary>
    public const double ShareWeight = 4;

    /// <summary>Each user group an issue affects raises its priority by this share.</summary>
    public const double GroupStep = 0.1;

    /// <summary>The factor of an issue found on at least one important page.</summary>
    public const double ImportantFactor = 1.5;

    /// <summary>The factor of the lowest WCAG level among an issue's criteria; a best practice has none.</summary>
    public static double LevelFactor(string? level) => level switch
    {
        "A" => 1.3,
        "AA" => 1.0,
        "AAA" => 0.7,
        _ => 0.5,
    };

    /// <summary>
    /// The priority of one issue: <c>severity × reach × level × groups × important</c>, where reach is
    /// <c>1 + 4 × pages / checked pages</c>, plus 2 when the issue is on two or more pages.
    /// </summary>
    public static IssuePriorityResult Compute(IssuePriorityInput input)
    {
        var pages = Math.Max(0, input.AffectedPages);
        var checkedPages = Math.Max(pages, input.CheckedPages);
        var share = checkedPages == 0 ? 0 : (double)pages / checkedPages;
        var shared = pages >= 2;
        var reach = 1 + ShareWeight * share + (shared ? SharedBonus : 0);

        var criteria = input.Criteria
            .Select(WcagCatalog.Find)
            .OfType<WcagCriterion>()
            .ToList();
        var level = criteria.Count == 0
            ? null
            : WcagCatalog.Levels.First(l => criteria.Any(c => c.Level == l));
        var groups = UserGroups.For(criteria.Select(c => c.Number));

        var severity = Severities.Parse(input.Impact);
        var score = AccessibilityScore.Weight(input.Impact)
            * reach
            * LevelFactor(level)
            * (1 + GroupStep * groups.Count)
            * (input.OnImportantPage ? ImportantFactor : 1);

        return new IssuePriorityResult(
            score,
            (int)Math.Round(score, MidpointRounding.AwayFromZero),
            severity.ToString().ToLowerInvariant(),
            pages,
            checkedPages,
            shared,
            level,
            groups,
            input.OnImportantPage);
    }
}

/// <summary>What the priority of one issue is computed from.</summary>
/// <param name="Impact">The most severe impact of its occurrences; an unknown one counts as minor.</param>
/// <param name="AffectedPages">The checked pages it was found on.</param>
/// <param name="CheckedPages">The pages the scan checked; 0 when unknown (an issue recorded by hand).</param>
/// <param name="Criteria">The success criteria its rule checks; none for a best practice.</param>
/// <param name="OnImportantPage">It was found on a page that matches one of the project's important page patterns.</param>
public sealed record IssuePriorityInput(
    string? Impact, int AffectedPages, int CheckedPages, IReadOnlyCollection<string> Criteria, bool OnImportantPage);

/// <summary>An issue's priority and what it was computed from, to explain it.</summary>
/// <param name="Score">The exact priority, which lists sort by.</param>
/// <param name="Value">The priority rounded to a whole number, as shown.</param>
/// <param name="Level">The lowest WCAG level among its criteria (A before AA); null for a best practice.</param>
/// <param name="Groups">The user groups it affects (see <see cref="UserGroups"/>), in a fixed order.</param>
public sealed record IssuePriorityResult(
    double Score,
    int Value,
    string Impact,
    int Pages,
    int CheckedPages,
    bool Shared,
    string? Level,
    IReadOnlyList<string> Groups,
    bool Important);

/// <summary>
/// The groups of users a failure of each success criterion mostly affects. This is Eqlio's own estimate, drawn from
/// the "Understanding" documents of WCAG; WCAG itself does not assign criteria to groups.
/// </summary>
public static class UserGroups
{
    /// <summary>The groups, in the order they are listed.</summary>
    public static readonly IReadOnlyList<string> All = ["blind", "lowVision", "colour", "deaf", "motor", "cognitive", "seizures"];

    private const string Blind = "blind";
    private const string LowVision = "lowVision";
    private const string Colour = "colour";
    private const string Deaf = "deaf";
    private const string Motor = "motor";
    private const string Cognitive = "cognitive";
    private const string Seizures = "seizures";

    /// <summary>The groups of each criterion in <see cref="WcagCatalog.All"/>.</summary>
    public static readonly FrozenDictionary<string, string[]> ByCriterion = new Dictionary<string, string[]>
    {
        ["1.1.1"] = [Blind, Deaf, Cognitive],
        ["1.2.1"] = [Blind, Deaf],
        ["1.2.2"] = [Deaf],
        ["1.2.3"] = [Blind],
        ["1.2.4"] = [Deaf],
        ["1.2.5"] = [Blind],
        ["1.2.6"] = [Deaf],
        ["1.2.7"] = [Blind],
        ["1.2.8"] = [Blind, Deaf],
        ["1.2.9"] = [Deaf],
        ["1.3.1"] = [Blind, Cognitive],
        ["1.3.2"] = [Blind, Cognitive],
        ["1.3.3"] = [Blind, LowVision, Colour, Cognitive],
        ["1.3.4"] = [LowVision, Motor],
        ["1.3.5"] = [Motor, Cognitive],
        ["1.3.6"] = [Blind, Cognitive],
        ["1.4.1"] = [Blind, LowVision, Colour],
        ["1.4.2"] = [Blind, Cognitive],
        ["1.4.3"] = [LowVision, Colour],
        ["1.4.4"] = [LowVision],
        ["1.4.5"] = [LowVision, Cognitive],
        ["1.4.6"] = [LowVision, Colour],
        ["1.4.7"] = [Deaf, Cognitive],
        ["1.4.8"] = [LowVision, Cognitive],
        ["1.4.9"] = [LowVision, Cognitive],
        ["1.4.10"] = [LowVision],
        ["1.4.11"] = [LowVision, Colour],
        ["1.4.12"] = [LowVision, Cognitive],
        ["1.4.13"] = [LowVision, Motor, Cognitive],
        ["2.1.1"] = [Blind, Motor],
        ["2.1.2"] = [Blind, Motor],
        ["2.1.3"] = [Blind, Motor],
        ["2.1.4"] = [Motor],
        ["2.2.1"] = [Blind, Motor, Cognitive],
        ["2.2.2"] = [Blind, LowVision, Cognitive],
        ["2.2.3"] = [Motor, Cognitive],
        ["2.2.4"] = [Cognitive],
        ["2.2.5"] = [Motor, Cognitive],
        ["2.2.6"] = [Motor, Cognitive],
        ["2.3.1"] = [Seizures],
        ["2.3.2"] = [Seizures],
        ["2.3.3"] = [Seizures, Cognitive],
        ["2.4.1"] = [Blind, Motor],
        ["2.4.2"] = [Blind, Cognitive],
        ["2.4.3"] = [Blind, Motor, Cognitive],
        ["2.4.4"] = [Blind, Cognitive],
        ["2.4.5"] = [Blind, Cognitive],
        ["2.4.6"] = [Blind, Cognitive],
        ["2.4.7"] = [LowVision, Motor, Cognitive],
        ["2.4.8"] = [Cognitive],
        ["2.4.9"] = [Blind, Cognitive],
        ["2.4.10"] = [Blind, Cognitive],
        ["2.4.11"] = [LowVision, Motor],
        ["2.4.12"] = [LowVision, Motor],
        ["2.4.13"] = [LowVision, Motor],
        ["2.5.1"] = [Motor],
        ["2.5.2"] = [Motor],
        ["2.5.3"] = [Blind, Motor],
        ["2.5.4"] = [Motor],
        ["2.5.5"] = [Motor],
        ["2.5.6"] = [Motor],
        ["2.5.7"] = [Motor],
        ["2.5.8"] = [Motor],
        ["3.1.1"] = [Blind, Cognitive],
        ["3.1.2"] = [Blind, Cognitive],
        ["3.1.3"] = [Cognitive],
        ["3.1.4"] = [Cognitive],
        ["3.1.5"] = [Cognitive],
        ["3.1.6"] = [Blind, Cognitive],
        ["3.2.1"] = [Blind, Cognitive],
        ["3.2.2"] = [Blind, Cognitive],
        ["3.2.3"] = [LowVision, Cognitive],
        ["3.2.4"] = [Blind, Cognitive],
        ["3.2.5"] = [Blind, Cognitive],
        ["3.2.6"] = [Cognitive],
        ["3.3.1"] = [Blind, Cognitive],
        ["3.3.2"] = [Blind, Cognitive],
        ["3.3.3"] = [Cognitive],
        ["3.3.4"] = [Motor, Cognitive],
        ["3.3.5"] = [Cognitive],
        ["3.3.6"] = [Motor, Cognitive],
        ["3.3.7"] = [Motor, Cognitive],
        ["3.3.8"] = [Cognitive],
        ["3.3.9"] = [Cognitive],
        ["4.1.1"] = [Blind],
        ["4.1.2"] = [Blind, Motor],
        ["4.1.3"] = [Blind],
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The groups any of these criteria affects, in the order of <see cref="All"/>.</summary>
    public static IReadOnlyList<string> For(IEnumerable<string> criteria)
    {
        var groups = criteria
            .SelectMany(number => ByCriterion.TryGetValue(number, out var found) ? found : [])
            .ToHashSet(StringComparer.Ordinal);
        return [.. All.Where(groups.Contains)];
    }
}

/// <summary>
/// The project's important page patterns: paths that start with <c>/</c> where <c>*</c> stands for any characters,
/// matched against the whole path and query string, as the include and exclude patterns are.
/// </summary>
public sealed class ImportantPages
{
    private readonly Regex[] _patterns;

    public ImportantPages(IEnumerable<string> patterns)
    {
        _patterns = [.. patterns.Select(ToRegex)];
    }

    public bool Any => _patterns.Length > 0;

    /// <summary>The page's address matches one of the patterns.</summary>
    public bool IsMatch(string? url)
    {
        if (_patterns.Length == 0 || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var path = uri.PathAndQuery;
        return _patterns.Any(p => p.IsMatch(path));
    }

    private static Regex ToRegex(string pattern)
    {
        var builder = new StringBuilder("^");
        foreach (var part in pattern.Split('*'))
        {
            builder.Append(Regex.Escape(part)).Append(".*");
        }

        builder.Length -= 2;
        builder.Append('$');
        return new Regex(builder.ToString(), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }
}
