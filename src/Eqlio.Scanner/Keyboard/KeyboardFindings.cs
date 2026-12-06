using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;

namespace Eqlio.Scanner.Keyboard;

/// <summary>
/// Turns a keyboard walk into findings. Only what the walk can tell for sure is a failure; the rest is left for a
/// person to review (<c>docs/keyboard-checks.md</c>).
/// </summary>
internal static class KeyboardFindings
{
    private static readonly IReadOnlyDictionary<string, EngineRuleInfo> Rules =
        KeyboardRules.Rules.ToDictionary(rule => rule.Id, StringComparer.Ordinal);

    /// <summary>The page itself, for findings about the whole page.</summary>
    private static readonly KeyboardWalker.Element Document = new("html", "html", "<html>");

    public static List<ScanIssue> From(
        IReadOnlyList<KeyboardWalker.Stop> stops,
        KeyboardWalk walk,
        bool hasMain,
        KeyboardWalker.SkipLink? skipLink,
        KeyboardWalker.Element? trapArea,
        bool trapHasExit,
        IReadOnlyList<KeyboardWalker.Element> unreachable,
        string viewport,
        IReadOnlySet<string> rules,
        int perRule)
    {
        var issues = new List<ScanIssue>();

        void Add(string ruleId, ScanIssueKind kind, string selector, string path, string html)
        {
            if (!rules.Contains(ruleId) || issues.Count(issue => issue.RuleId == ruleId) >= perRule)
            {
                return;
            }

            // The same element can be reached twice (a stop and an area); it is one finding.
            if (issues.Any(issue => issue.RuleId == ruleId && issue.Selector == selector))
            {
                return;
            }

            var rule = Rules[ruleId];
            var (fingerprint, signature) = IssueFingerprint.Compute(ruleId, path, html);
            issues.Add(new ScanIssue
            {
                Fingerprint = fingerprint,
                Signature = signature,
                Kind = kind,
                RuleId = ruleId,
                Impact = rule.Impact ?? "moderate",
                Help = rule.Help,
                Description = rule.Description,
                Viewports = [viewport],
                Selector = selector,
                Html = html,
            });
        }

        void AddStop(string ruleId, ScanIssueKind kind, KeyboardWalker.Stop stop) =>
            Add(ruleId, kind, stop.Element.Selector, stop.Element.Path, stop.Element.Html);

        foreach (var stop in stops)
        {
            switch (stop.Public.FocusVisible)
            {
                case KeyboardFocusVisibility.None:
                    AddStop(KeyboardRules.FocusVisible, ScanIssueKind.Violation, stop);
                    break;
                case KeyboardFocusVisibility.Faint or KeyboardFocusVisibility.Offscreen:
                    AddStop(KeyboardRules.FocusVisible, ScanIssueKind.NeedsReview, stop);
                    break;
            }

            if (stop.Public.Obscured == KeyboardObscured.Entirely)
            {
                AddStop(KeyboardRules.FocusObscured, stop.Element.Opaque ? ScanIssueKind.Violation : ScanIssueKind.NeedsReview, stop);
            }

            if (stop.Public.TabIndex > 0)
            {
                AddStop(KeyboardRules.FocusOrder, ScanIssueKind.NeedsReview, stop);
            }
        }

        foreach (var index in BackwardJumps(walk))
        {
            AddStop(KeyboardRules.FocusOrder, ScanIssueKind.NeedsReview, stops[index]);
        }

        if (trapArea is not null)
        {
            Add(KeyboardRules.Trap, trapHasExit ? ScanIssueKind.NeedsReview : ScanIssueKind.Violation, trapArea.Selector, trapArea.Path, trapArea.Html);
        }

        if (skipLink is { } link)
        {
            if (!link.TargetExists || !link.Works)
            {
                AddStop(KeyboardRules.SkipLink, ScanIssueKind.Violation, link.Stop);
            }
        }
        else if (NeedsSkipLink(stops, hasMain))
        {
            Add(KeyboardRules.SkipLink, ScanIssueKind.NeedsReview, Document.Selector, Document.Path, Document.Html);
        }

        foreach (var element in unreachable)
        {
            Add(KeyboardRules.Unreachable, ScanIssueKind.NeedsReview, element.Selector, element.Path, element.Html);
        }

        return issues;
    }

    /// <summary>
    /// Whether a page without a skip link has enough stops before its main content to need one: a person then decides
    /// whether its landmarks or headings let people bypass them.
    /// </summary>
    internal static bool NeedsSkipLink(IReadOnlyList<KeyboardWalker.Stop> stops, bool hasMain)
    {
        if (!hasMain)
        {
            return stops.Count >= KeyboardWalker.StopsWithoutMain;
        }

        var beforeMain = stops.TakeWhile(stop => !stop.Element.InMain).Count();
        return beforeMain >= KeyboardWalker.StopsBeforeMain;
    }

    /// <summary>
    /// Stops (0-based) where focus jumps back up the page by more than half a viewport. Stops in fixed or sticky
    /// content, without a size, or inside a frame are not compared: their place on the page says nothing about order.
    /// </summary>
    internal static IEnumerable<int> BackwardJumps(KeyboardWalk walk)
    {
        var threshold = Math.Max(walk.ViewportHeight / 2, 200);
        KeyboardStop? before = null;
        for (var index = 0; index < walk.Stops.Count; index++)
        {
            var stop = walk.Stops[index];
            if (stop.Fixed || stop.InFrame || stop.Width * stop.Height < 4 || stop.FocusVisible == KeyboardFocusVisibility.Offscreen)
            {
                continue;
            }

            if (before is not null && stop.Y + stop.Height <= before.Y - threshold)
            {
                yield return index;
            }

            before = stop;
        }
    }
}
