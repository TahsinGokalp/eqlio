using System.Globalization;
using System.Text;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Standalone;

namespace Eqlio.Cli;

/// <summary>
/// A pull or merge request comment in Markdown: against a baseline, the new, fixed and remaining failures by
/// severity, the first new failures with their rule, success criteria and element, the fixed ones, and a link to
/// the full report. A hidden marker on the first line lets <see cref="CommentPoster"/> find and update the comment
/// an earlier run wrote instead of adding another.
/// </summary>
internal static class CommentReport
{
    /// <summary>The first line of every comment; an HTML comment, so it is not shown.</summary>
    public const string Marker = "<!-- eqlio-pr-comment -->";

    public const int DefaultMaxIssues = 10;

    public const int MostIssues = 50;

    /// <summary>
    /// Most characters in a comment. GitHub refuses comments over 65,536 characters; the rest is left for the
    /// footer and for characters that count double.
    /// </summary>
    public const int MaxLength = 60_000;

    /// <summary>Most characters of an element's HTML shown; the full report has the rest.</summary>
    public const int MaxHtml = 400;

    /// <summary>Most lines of an element's HTML shown.</summary>
    public const int MaxHtmlLines = 8;

    public static string Build(CliReport report, string language, int maxIssues = DefaultMaxIssues, Uri? reportUrl = null)
    {
        var t = new CliTexts(language);
        var failures = report.Issues.Where(issue => issue.Kind == ScanIssueKind.Violation).ToList();
        var baseline = report.Baseline;
        var fresh = baseline is null ? failures : failures.Where(issue => issue.New == true).ToList();
        var remaining = baseline is null ? [] : failures.Where(issue => issue.New == false).ToList();
        var fixedEntries = baseline?.Fixed ?? [];

        var md = new StringBuilder();
        md.Append(Marker).Append('\n');
        var headline = baseline is null
            ? t.Format("commentHeadlineNoBaseline", failures.Count)
            : t.Format("commentHeadline", fresh.Count, fixedEntries.Count, remaining.Count);
        md.Append($"## {Text(t["title"])}{t.Colon}{Text(headline)}\n\n");
        md.Append($"**{Text(t["result"])}:** {Text(TerminalSummary.Result(report, t))}\n\n");

        var facts = new List<string>();
        if (report.WcagVersion is not null)
        {
            facts.Add($"{t["rules"]}{t.Colon}WCAG {report.WcagVersion} {report.WcagLevel}");
        }

        facts.Add($"{t["pages"]}{t.Colon}{report.Summary.PagesChecked.ToString(CultureInfo.InvariantCulture)}");
        if (report.Summary.PagesNotChecked > 0)
        {
            facts.Add(t.Format("pagesNotChecked", report.Summary.PagesNotChecked));
        }

        facts.Add($"{t["needsReview"]}{t.Colon}{report.Summary.NeedsReview.ToString(CultureInfo.InvariantCulture)}");
        md.Append(Text(string.Join(" · ", facts))).Append("\n\n");

        // The table: one row per severity, so the counts can be read across.
        if (baseline is null)
        {
            md.Append($"| {Text(t["severity"])} | {Text(t["failures"])} |\n|---|---:|\n");
            foreach (var severity in CliParser.Severities)
            {
                md.Append($"| {Text(t[severity])} | {Count(failures, severity)} |\n");
            }

            md.Append($"| **{Text(t["total"])}** | **{failures.Count}** |\n");
        }
        else
        {
            md.Append($"| {Text(t["severity"])} | {Text(t["colNew"])} | {Text(t["colFixed"])} | {Text(t["colRemaining"])} |\n|---|---:|---:|---:|\n");
            foreach (var severity in CliParser.Severities)
            {
                md.Append($"| {Text(t[severity])} | {Count(fresh, severity)} | {fixedEntries.Count(e => e.Impact == severity)} | {Count(remaining, severity)} |\n");
            }

            md.Append($"| **{Text(t["total"])}** | **{fresh.Count}** | **{fixedEntries.Count}** | **{remaining.Count}** |\n");
        }

        var footer = Footer(report, t, reportUrl);
        var cut = false;

        var heading = baseline is null ? t["failures"] : t["newFailures"];
        if (fresh.Count > 0)
        {
            var shown = Math.Min(maxIssues, fresh.Count);
            md.Append($"\n### {Text(heading)}{(fresh.Count > shown ? $" ({Text(t.Format("firstOf", shown, fresh.Count))})" : string.Empty)}\n\n");
            var listed = 0;
            foreach (var issue in fresh.Take(shown))
            {
                var block = IssueBlock(issue, t, listed + 1);
                if (md.Length + block.Length + footer.Length + 400 > MaxLength)
                {
                    cut = true;
                    break;
                }

                md.Append(block);
                listed++;
            }

            if (fresh.Count > listed)
            {
                md.Append($"\n{Text(t.Format("commentMore", fresh.Count - listed))}\n");
            }
        }
        else if (baseline is not null)
        {
            md.Append($"\n{Text(t["noNewFailures"])}\n");
        }
        else
        {
            md.Append($"\n{Text(t["noFailures"])}\n");
        }

        if (fixedEntries.Count > 0)
        {
            md.Append($"\n### {Text(t["fixedFailures"])}\n\n{Text(t["fixedNote"])}\n\n");
            var listed = 0;
            foreach (var entry in fixedEntries.Take(maxIssues))
            {
                var help = Eqlio.Core.Rules.RuleTexts.Help(t.Language, entry.RuleId, entry.RuleId).Text;
                var where = string.Join(", ", new[] { entry.Page, entry.Selector }.OfType<string>().Select(MarkdownReport.Code));
                var line = $"- **{Text(t[entry.Impact])}**{t.Colon}{Text(help)} ({MarkdownReport.Code(entry.RuleId)}){(where.Length > 0 ? $", {where}" : string.Empty)}\n";
                if (md.Length + line.Length + footer.Length + 400 > MaxLength)
                {
                    cut = true;
                    break;
                }

                md.Append(line);
                listed++;
            }

            if (fixedEntries.Count > listed)
            {
                md.Append($"\n{Text(t.Format("commentMore", fixedEntries.Count - listed))}\n");
            }
        }

        if (baseline is not null && baseline.NotFound > fixedEntries.Count)
        {
            md.Append($"\n{Text(t.Format("notCheckedNote", baseline.NotFound - fixedEntries.Count))}\n");
        }

        if (baseline is null)
        {
            md.Append($"\n{Text(t["commentNoBaseline"])}\n");
        }

        if (cut)
        {
            md.Append($"\n{Text(t["commentCut"])}\n");
        }

        md.Append(footer);
        return md.ToString();
    }

    private static int Count(IEnumerable<CliIssue> issues, string severity) => issues.Count(issue => issue.Impact == severity);

    private static string Footer(CliReport report, CliTexts t, Uri? reportUrl)
    {
        var link = reportUrl is not null
            ? $"[{Text(t["fullReport"])}]({reportUrl.AbsoluteUri.Replace(")", "%29", StringComparison.Ordinal)})"
            : Text(t["reportInArtifacts"]);
        return $"\n{link}\n\n<sub>{Text(t["generated"])}</sub>\n";
    }

    private static string IssueBlock(CliIssue issue, CliTexts t, int number)
    {
        var block = new StringBuilder();
        block.Append($"{number}. **{Text(t[issue.Impact])}**{t.Colon}{Text(issue.Help)}  \n");
        var rule = issue.HelpUrl is { Length: > 0 } url && Uri.TryCreate(url, UriKind.Absolute, out var help) && help.Scheme is "https" or "http"
            ? $"[{MarkdownReport.Code(issue.RuleId)}]({help.AbsoluteUri.Replace(")", "%29", StringComparison.Ordinal)})"
            : MarkdownReport.Code(issue.RuleId);
        var criteria = issue.Criteria.Count > 0
            ? $"{t["criteria"]} {string.Join("; ", issue.Criteria.Select(c => $"{c.Number} {c.Name} ({c.Level})"))}"
            : t["bestPractice"];
        block.Append($"   {Text(t["rule"])}{t.Colon}{rule}. {Text(criteria)}. {Text(t.Format("elements", issue.OccurrenceCount, issue.Pages.Count))}.");
        if (issue.Example is { } example && (example.PageUrl is not null || example.Selector is not null))
        {
            var where = string.Join(", ", new[] { example.PageUrl, example.Selector }.OfType<string>().Select(MarkdownReport.Code));
            block.Append($"  \n   {Text(t["element"])}{t.Colon}{where}");
        }

        block.Append('\n');
        if (issue.Example?.Html is { Length: > 0 } html)
        {
            block.Append(CodeBlock(html, "   "));
        }

        return block.ToString();
    }

    /// <summary>
    /// A page's HTML as a fenced code block, never as markup: the fence is longer than any run of backticks in it,
    /// control characters are dropped, and it is cut to a few lines.
    /// </summary>
    internal static string CodeBlock(string html, string indent)
    {
        var clean = new StringBuilder(Math.Min(html.Length, MaxHtml + 1));
        var shortened = false;
        foreach (var c in html.ReplaceLineEndings("\n").TrimEnd())
        {
            if (clean.Length >= MaxHtml)
            {
                shortened = true;
                break;
            }

            if (c == '\n' || c == '\t' || !char.IsControl(c))
            {
                clean.Append(c == '\t' ? ' ' : c);
            }
        }

        var all = clean.ToString().Split('\n');
        var lines = all.Take(MaxHtmlLines).ToList();
        if (shortened || all.Length > MaxHtmlLines)
        {
            lines[^1] += " …";
        }

        var longest = 0;
        foreach (var line in lines)
        {
            var run = 0;
            foreach (var c in line)
            {
                run = c == '`' ? run + 1 : 0;
                longest = Math.Max(longest, run);
            }
        }

        var fence = new string('`', Math.Max(3, longest + 1));
        var block = new StringBuilder();
        block.Append(indent).Append(fence).Append("html\n");
        foreach (var line in lines)
        {
            block.Append(indent).Append(line).Append('\n');
        }

        block.Append(indent).Append(fence).Append('\n');
        return block.ToString();
    }

    private static string Text(string value) => MarkdownReport.Text(value);
}
