using Eqlio.Core.Wcag;

namespace Eqlio.Core.Rules;

/// <summary>A rule as the engine describes it.</summary>
public sealed record EngineRuleInfo(
    string Id,
    string? Impact,
    bool Enabled,
    IReadOnlyList<string> Tags,
    string Help,
    string? Description,
    string? HelpUrl);

/// <summary>A rule catalog and what does not fit in it.</summary>
/// <param name="Problems">
/// Rules the catalog cannot place: unknown success criteria, WCAG rules without a criterion, rules without a
/// severity. Empty when the engine and <see cref="WcagCatalog"/> agree.
/// </param>
public sealed record RuleCatalogBuild(RuleCatalog Catalog, IReadOnlyList<string> Problems);

/// <summary>Builds the rule catalog of an engine version from the engine's own rule list.</summary>
public static class RuleCatalogBuilder
{
    public const string BestPracticeTag = "best-practice";
    public const string ExperimentalTag = "experimental";
    public const string DeprecatedTag = "deprecated";

    private static readonly HashSet<string> Impacts = ["critical", "serious", "moderate", "minor"];

    public static RuleCatalogBuild Build(string engineVersion, IEnumerable<EngineRuleInfo> rules, DateTimeOffset now)
    {
        var problems = new List<string>();
        var catalog = new RuleCatalog { EngineVersion = engineVersion, CreatedAt = now };

        foreach (var info in rules.OrderBy(rule => rule.Id, StringComparer.Ordinal))
        {
            var criteria = new List<WcagCriterion>();
            var wcagTagged = false;
            foreach (var tag in info.Tags)
            {
                if (WcagCatalog.IsCriterionTag(tag))
                {
                    wcagTagged = true;
                    if (WcagCatalog.FromTag(tag) is { } criterion)
                    {
                        criteria.Add(criterion);
                    }
                    else
                    {
                        problems.Add($"Rule {info.Id}: tag {tag} names no known WCAG success criterion.");
                    }
                }
                else if (tag.StartsWith("wcag", StringComparison.Ordinal))
                {
                    // A level tag such as wcag2aa or wcag21a.
                    wcagTagged = true;
                }
            }

            var bestPractice = info.Tags.Contains(BestPracticeTag);
            var experimental = info.Tags.Contains(ExperimentalTag);
            var deprecated = info.Tags.Contains(DeprecatedTag);

            if (wcagTagged && criteria.Count == 0 && !deprecated)
            {
                problems.Add($"Rule {info.Id} is a WCAG rule but names no success criterion.");
            }

            if (!wcagTagged && !bestPractice && !deprecated && !experimental)
            {
                problems.Add($"Rule {info.Id} is neither a WCAG rule nor a best practice.");
            }

            var impact = info.Impact;
            if (impact is null || !Impacts.Contains(impact))
            {
                problems.Add($"Rule {info.Id} has no known severity ({impact ?? "none"}).");
                impact = "minor";
            }

            catalog.Rules.Add(new EngineRule
            {
                EngineVersion = engineVersion,
                RuleId = info.Id,
                Impact = impact,
                BestPractice = bestPractice,
                EnabledByDefault = info.Enabled,
                Experimental = experimental,
                Deprecated = deprecated,
                Help = info.Help,
                Description = info.Description,
                HelpUrl = info.HelpUrl,
                Tags = [.. info.Tags],
                Criteria = [.. criteria.Select(c => c.Number).Distinct().Order(Comparer<string>.Create(WcagCatalog.CompareNumbers))],
            });
        }

        return new RuleCatalogBuild(catalog, problems);
    }

    /// <summary>
    /// Compares the automation status of every criterion with the rules: a criterion marked manual must have no rule
    /// that scans run, and one marked automated or partial must have at least one.
    /// </summary>
    public static IReadOnlyList<string> CheckAutomation(IEnumerable<EngineRule> rules)
    {
        var covered = rules
            .Where(rule => rule.Runnable)
            .SelectMany(rule => rule.Criteria.Select(number => (number, rule.RuleId)))
            .GroupBy(pair => pair.number)
            .ToDictionary(group => group.Key, group => group.Select(pair => pair.RuleId).ToList());

        var problems = new List<string>();
        foreach (var criterion in WcagCatalog.All)
        {
            var ruleIds = covered.GetValueOrDefault(criterion.Number);
            if (criterion.Automation == WcagAutomation.Manual && ruleIds is not null)
            {
                problems.Add($"Criterion {criterion.Number} is marked manual, but rules check it: {string.Join(", ", ruleIds)}.");
            }
            else if (criterion.Automation != WcagAutomation.Manual && ruleIds is null)
            {
                problems.Add($"Criterion {criterion.Number} is marked {criterion.Automation.ToString().ToLowerInvariant()}, but no rule checks it.");
            }
        }

        return problems;
    }
}
