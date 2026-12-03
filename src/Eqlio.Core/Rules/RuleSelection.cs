using Eqlio.Core.Wcag;

namespace Eqlio.Core.Rules;

/// <summary>Chooses the rules a scan runs from the project's WCAG version and level.</summary>
public static class RuleSelection
{
    /// <summary>
    /// A rule runs when it checks at least one success criterion the version and level include, or when it is a best
    /// practice the engine runs by default. Experimental and deprecated rules never run.
    /// </summary>
    /// <remarks>
    /// A WCAG rule runs even if the engine leaves it off by default (for example 2.5.8 Target Size in WCAG 2.2),
    /// because the project asked for that criterion.
    /// </remarks>
    public static bool Runs(EngineRule rule, string wcagVersion, string wcagLevel)
    {
        if (!rule.Runnable)
        {
            return false;
        }

        if (rule.Criteria.Length > 0)
        {
            return rule.Criteria.Any(number => WcagCatalog.Find(number)?.AppliesTo(wcagVersion, wcagLevel) == true);
        }

        return rule.BestPractice && rule.EnabledByDefault;
    }

    public static string[] Select(IEnumerable<EngineRule> rules, string wcagVersion, string wcagLevel) =>
        [.. rules.Where(rule => Runs(rule, wcagVersion, wcagLevel)).Select(rule => rule.RuleId).Order(StringComparer.Ordinal)];
}
