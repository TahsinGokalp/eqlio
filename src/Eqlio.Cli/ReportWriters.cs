using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Eqlio.Core.Scans;

namespace Eqlio.Cli;

/// <summary>
/// The summary printed in the terminal: plain lines that read the same in a screen reader, with every severity and
/// result named in words. Colour, when on, only repeats what the words say.
/// </summary>
internal static class TerminalSummary
{
    private const string Bold = "\u001b[1m";
    private const string Red = "\u001b[31m";
    private const string Reset = "\u001b[0m";

    public static void Write(TextWriter output, CliReport report, bool color)
    {
        var t = new CliTexts(report.Language);
        output.WriteLine($"{t["title"]}");
        if (report.Directory is not null)
        {
            output.WriteLine($"{t["directory"]}{t.Colon}{report.Directory}");
        }

        if (report.Url is not null)
        {
            output.WriteLine($"{t["address"]}{t.Colon}{report.Url}");
        }

        if (report.Sitemap is not null)
        {
            output.WriteLine($"{t["sitemap"]}{t.Colon}{report.Sitemap}");
        }

        if (report.Server is not null)
        {
            output.WriteLine($"{t["server"]}{t.Colon}{report.Server}");
            output.WriteLine($"{t["scanId"]}{t.Colon}{report.ScanId} ({report.ScanStatus})");
        }

        if (report.WcagVersion is not null)
        {
            output.WriteLine($"{t["rules"]}{t.Colon}WCAG {report.WcagVersion} {report.WcagLevel}, {t["engine"]} {report.EngineVersion}");
        }

        if (report.Viewports.Count > 0)
        {
            output.WriteLine($"{t["viewports"]}{t.Colon}{string.Join(", ", report.Viewports)}");
        }

        var pages = $"{t["pages"]}{t.Colon}{report.Summary.PagesChecked}";
        if (report.Summary.PagesNotChecked > 0)
        {
            pages += $" ({t.Format("pagesNotChecked", report.Summary.PagesNotChecked)})";
        }

        output.WriteLine(pages);
        if (report.Summary.LimitReached)
        {
            output.WriteLine(t["limit"]);
        }

        output.WriteLine();
        var bySeverity = string.Join(", ", CliParser.Severities
            .Where(s => report.Summary.FailuresBySeverity.GetValueOrDefault(s) > 0)
            .Select(s => $"{report.Summary.FailuresBySeverity[s]} {t[s].ToLowerInvariant()}"));
        output.WriteLine($"{t["failures"]}{t.Colon}{report.Summary.Failures}{(bySeverity.Length > 0 ? $" ({bySeverity})" : string.Empty)}");
        output.WriteLine($"{t["needsReview"]}{t.Colon}{report.Summary.NeedsReview}");
        if (BaselineLine(report, t) is { } baselineLine)
        {
            output.WriteLine(baselineLine);
        }

        // New failures first, so they are read before the known ones.
        var failures = report.Issues.Where(i => i.Kind == ScanIssueKind.Violation).OrderBy(i => i.New == false).ToList();
        if (failures.Count == 0)
        {
            output.WriteLine(t["noFailures"]);
        }

        var number = 0;
        foreach (var issue in failures)
        {
            number++;
            output.WriteLine();
            var severity = Severity(issue, t);
            var label = color && StandaloneRank(issue.Impact) <= 1 && issue.New != false ? $"{Bold}{Red}{severity}{Reset}" : severity;
            output.WriteLine($"{number}. {label}{t.Colon}{issue.Help}");
            var criteria = issue.Criteria.Count > 0
                ? $"{t["criteria"]} {string.Join("; ", issue.Criteria.Select(c => $"{c.Number} {c.Name} ({c.Level})"))}"
                : t["bestPractice"];
            output.WriteLine($"   {t["rule"]}{t.Colon}{issue.RuleId}. {criteria}");
            output.WriteLine($"   {t.Format("elements", issue.OccurrenceCount, issue.Pages.Count)}. {t["foundAt"]}{t.Colon}{string.Join(", ", issue.Viewports)}");
            if (issue.Example is { } example)
            {
                var where = example.Selector is not null ? $"{example.PageUrl}, {t["selector"]}{t.Colon}{example.Selector}" : example.PageUrl;
                output.WriteLine($"   {t["example"]}{t.Colon}{where}");
            }
        }

        var notChecked = report.Pages.Where(p => p.Status != ScanPageStatus.Completed).ToList();
        if (notChecked.Count > 0)
        {
            output.WriteLine();
            output.WriteLine($"{t["pagesHeading"]}, {t.Format("pagesNotChecked", notChecked.Count)}:");
            foreach (var page in notChecked)
            {
                output.WriteLine($"- {page.Url}: {page.Problem ?? page.Reason?.ToString()}");
            }
        }

        output.WriteLine();
        var result = Result(report, t);
        output.WriteLine(color ? $"{Bold}{t["result"]}{t.Colon}{result}{Reset}" : $"{t["result"]}{t.Colon}{result}");
    }

    /// <summary>The result line's words, the same in the summary and the reports.</summary>
    public static string Result(CliReport report, CliTexts t)
    {
        var failures = report.Issues.Where(i => i.Kind == ScanIssueKind.Violation).ToList();
        int AtThreshold(IEnumerable<CliIssue> issues) => issues.Count(i => StandaloneRank(i.Impact) <= StandaloneRank(report.FailOn!));
        if (report.Baseline is { } baseline)
        {
            if (baseline.Updated)
            {
                return t.Format("resultUpdated", baseline.NewFailures + baseline.KnownFailures);
            }

            var fresh = failures.Where(i => i.New == true).ToList();
            return report.FailOn is null
                ? t.Format("resultNoThresholdNew", fresh.Count)
                : report.Failed
                    ? t.Format("resultFailedNew", AtThreshold(fresh), report.FailOn, baseline.KnownFailures)
                    : t.Format("resultPassedNew", report.FailOn, baseline.KnownFailures);
        }

        return report.FailOn is null
            ? t.Format("resultNoThreshold", report.Summary.Failures)
            : report.Failed
                ? t.Format("resultFailed", AtThreshold(failures), report.FailOn)
                : t.Format("resultPassed", report.FailOn);
    }

    /// <summary>The baseline line, or null without a baseline.</summary>
    public static string? BaselineLine(CliReport report, CliTexts t) => report.Baseline is { } b
        ? $"{t["baseline"]}{t.Colon}{t.Format("baselineLine", b.File, b.NewFailures, b.KnownFailures, b.NotFound)}"
        : null;

    /// <summary>The issue's severity, with "new" or "known" when a baseline was given.</summary>
    public static string Severity(CliIssue issue, CliTexts t) => issue.New switch
    {
        true => $"{t[issue.Impact]} ({t["new"]})",
        false => $"{t[issue.Impact]} ({t["known"]})",
        null => t[issue.Impact],
    };

    private static int StandaloneRank(string impact) => Eqlio.Scanner.Standalone.StandaloneScan.ImpactRank(impact);
}

internal static class JsonReport
{
    public static string Serialize(CliReport report) => JsonSerializer.Serialize(report, CliReport.JsonOptions);
}

/// <summary>
/// A report in one HTML file: no scripts, no outside resources, headings for every part, lists and a table with a
/// caption; severities and results are words, not colours. Light and dark follow the reader's setting.
/// </summary>
internal static class HtmlReport
{
    public static string Build(CliReport report)
    {
        var t = new CliTexts(report.Language);
        var html = new StringBuilder();
        var target = report.Directory ?? report.Url ?? report.Sitemap ?? report.Server ?? string.Empty;
        html.Append($$"""
            <!DOCTYPE html>
            <html lang="{{t.Language}}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'">
            <title>{{E(t["title"])}}{{t.Colon}}{{E(target)}}</title>
            <style>
            :root { color-scheme: light dark; --fg: #1a1a1a; --bg: #ffffff; --muted: #4a4a4a; --line: #767676; --link: #0842a0; }
            @media (prefers-color-scheme: dark) { :root { --fg: #f2f2f2; --bg: #121212; --muted: #c8c8c8; --line: #8a8a8a; --link: #8ab4f8; } }
            body { font-family: system-ui, sans-serif; line-height: 1.5; color: var(--fg); background: var(--bg); margin: 0 auto; padding: 1rem; max-width: 60rem; }
            a { color: var(--link); }
            a:focus-visible { outline: 3px solid var(--link); outline-offset: 2px; }
            dl.facts { display: grid; grid-template-columns: max-content 1fr; gap: .25rem 1rem; }
            dl.facts dt { font-weight: 600; }
            dl.facts dd { margin: 0; overflow-wrap: anywhere; }
            section.issue { border-top: 1px solid var(--line); padding-top: .5rem; margin-top: 1rem; }
            code, pre { font-family: ui-monospace, monospace; overflow-wrap: anywhere; white-space: pre-wrap; }
            pre { border: 1px solid var(--line); padding: .5rem; }
            table { border-collapse: collapse; width: 100%; }
            th, td { border: 1px solid var(--line); padding: .25rem .5rem; text-align: start; vertical-align: top; overflow-wrap: anywhere; }
            .note { color: var(--muted); }
            </style>
            </head>
            <body>
            <main>
            <h1>{{E(t["title"])}}</h1>
            <dl class="facts">

            """);
        Fact(html, t["directory"], report.Directory);
        Fact(html, t["address"], report.Url);
        Fact(html, t["sitemap"], report.Sitemap);
        Fact(html, t["server"], report.Server);
        Fact(html, t["scanId"], report.ScanId is null ? null : $"{report.ScanId} ({report.ScanStatus})");
        Fact(html, t["rules"], report.WcagVersion is null ? null : $"WCAG {report.WcagVersion} {report.WcagLevel}, {t["engine"]} {report.EngineVersion}");
        Fact(html, t["viewports"], report.Viewports.Count > 0 ? string.Join(", ", report.Viewports) : null);
        Fact(html, t["started"], report.StartedAt.ToString("u", CultureInfo.InvariantCulture));
        Fact(html, t["finished"], report.FinishedAt.ToString("u", CultureInfo.InvariantCulture));
        var pages = report.Summary.PagesChecked.ToString(CultureInfo.InvariantCulture);
        if (report.Summary.PagesNotChecked > 0)
        {
            pages += $" ({t.Format("pagesNotChecked", report.Summary.PagesNotChecked)})";
        }

        Fact(html, t["pages"], pages);
        html.Append("</dl>\n");
        if (report.Summary.LimitReached)
        {
            html.Append($"<p>{E(t["limit"])}</p>\n");
        }

        html.Append($"<h2>{E(t["summary"])}</h2>\n<ul>\n");
        html.Append($"<li>{E(t["failures"])}{t.Colon}{report.Summary.Failures}</li>\n");
        foreach (var severity in CliParser.Severities)
        {
            html.Append($"<li>{E(t[severity])}{t.Colon}{report.Summary.FailuresBySeverity.GetValueOrDefault(severity)}</li>\n");
        }

        html.Append($"<li>{E(t["needsReview"])}{t.Colon}{report.Summary.NeedsReview}</li>\n");
        if (TerminalSummary.BaselineLine(report, t) is { } baselineLine)
        {
            html.Append($"<li>{E(baselineLine)}</li>\n");
        }

        html.Append("</ul>\n");
        html.Append($"<p><strong>{E(t["result"])}:</strong> {E(TerminalSummary.Result(report, t))}</p>\n");

        var failures = report.Issues.Where(i => i.Kind == ScanIssueKind.Violation).ToList();
        if (report.Baseline is null)
        {
            html.Append($"<h2>{E(t["failures"])}</h2>\n");
            if (failures.Count == 0)
            {
                html.Append($"<p>{E(t["noFailures"])}</p>\n");
            }

            Issues(html, t, failures);
        }
        else
        {
            var fresh = failures.Where(i => i.New == true).ToList();
            html.Append($"<h2>{E(t["newFailures"])}{t.Colon}{fresh.Count}</h2>\n");
            if (fresh.Count == 0)
            {
                html.Append($"<p>{E(t["noNewFailures"])}</p>\n");
            }

            Issues(html, t, fresh);
            var known = failures.Where(i => i.New == false).ToList();
            if (known.Count > 0)
            {
                html.Append($"<h2>{E(t["knownFailures"])}{t.Colon}{known.Count}</h2>\n");
                Issues(html, t, known);
            }
        }

        var review = report.Issues.Where(i => i.Kind == ScanIssueKind.NeedsReview).ToList();
        if (review.Count > 0)
        {
            html.Append($"<h2>{E(t["needsReviewLong"])}</h2>\n");
            Issues(html, t, review);
        }

        if (report.Pages.Count > 0)
        {
            html.Append($"<h2>{E(t["pagesHeading"])}</h2>\n<table>\n<caption>{E(t["pagesHeading"])}</caption>\n<thead><tr>");
            html.Append($"<th scope=\"col\">{E(t["page"])}</th><th scope=\"col\">{E(t["status"])}</th><th scope=\"col\">{E(t["failures"])}</th><th scope=\"col\">{E(t["needsReview"])}</th>");
            html.Append("</tr></thead>\n<tbody>\n");
            foreach (var page in report.Pages)
            {
                var status = page.Status switch
                {
                    ScanPageStatus.Completed => t["completed"],
                    ScanPageStatus.Skipped => t["skipped"],
                    _ => t["failed"],
                };
                if (page.Problem is not null)
                {
                    status += t.Colon + page.Problem;
                }

                var name = page.Title is { Length: > 0 } title ? $"{E(title)}<br><code>{E(page.Url)}</code>" : $"<code>{E(page.Url)}</code>";
                html.Append($"<tr><th scope=\"row\">{name}</th><td>{E(status)}</td><td>{page.Failures}</td><td>{page.NeedsReview}</td></tr>\n");
            }

            html.Append("</tbody>\n</table>\n");
        }

        html.Append($"</main>\n<footer>\n<p class=\"note\">{E(t["generated"])}</p>\n</footer>\n</body>\n</html>\n");
        return html.ToString();
    }

    private static void Issues(StringBuilder html, CliTexts t, IReadOnlyList<CliIssue> issues)
    {
        foreach (var issue in issues)
        {
            html.Append("<section class=\"issue\">\n");
            html.Append($"<h3>{E(t[issue.Impact])}{t.Colon}{E(issue.Help)}</h3>\n<dl class=\"facts\">\n");
            Fact(html, t["rule"], issue.RuleId);
            Fact(html, t["criteria"], issue.Criteria.Count > 0
                ? string.Join("; ", issue.Criteria.Select(c => $"{c.Number} {c.Name} ({c.Level})"))
                : t["bestPractice"]);
            Fact(html, t["found"], t.Format("elements", issue.OccurrenceCount, issue.Pages.Count));
            Fact(html, t["foundAt"], string.Join(", ", issue.Viewports));
            html.Append("</dl>\n");
            if (issue.Pages.Count > 0)
            {
                html.Append($"<p>{E(t["pagesHeading"])}:</p>\n<ul>\n");
                foreach (var page in issue.Pages.Take(50))
                {
                    html.Append($"<li><code>{E(page)}</code></li>\n");
                }

                html.Append("</ul>\n");
            }

            if (issue.Example is { } example)
            {
                html.Append($"<p>{E(t["example"])}{t.Colon}<code>{E(example.Selector ?? string.Empty)}</code></p>\n");
                if (example.Html is { Length: > 0 } snippet)
                {
                    html.Append($"<pre><code>{E(snippet)}</code></pre>\n");
                }
            }

            if (issue.HelpUrl is { Length: > 0 } helpUrl && Uri.TryCreate(helpUrl, UriKind.Absolute, out var help) && help.Scheme is "https" or "http")
            {
                html.Append($"<p><a href=\"{E(help.AbsoluteUri)}\">{E(t["moreInfo"])}{t.Colon}{E(issue.RuleId)}</a></p>\n");
            }

            html.Append("</section>\n");
        }
    }

    private static void Fact(StringBuilder html, string name, string? value)
    {
        if (value is not null)
        {
            html.Append($"<dt>{E(name)}</dt><dd>{E(value)}</dd>\n");
        }
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
}

/// <summary>
/// A short summary in Markdown, for a CI job summary or a merge request: headings, lists and words, with the
/// failures (new ones first, when a baseline was given) up to a limit; the HTML report has the rest.
/// </summary>
internal static class MarkdownReport
{
    /// <summary>Most failures listed; a job summary has a size limit and is read on one screen.</summary>
    public const int MaxListed = 30;

    public static string Build(CliReport report)
    {
        var t = new CliTexts(report.Language);
        var md = new StringBuilder();
        md.Append($"## {Text(t["title"])}\n\n");
        Fact(md, t["directory"], report.Directory, t.Colon);
        Fact(md, t["address"], report.Url, t.Colon);
        Fact(md, t["sitemap"], report.Sitemap, t.Colon);
        Fact(md, t["server"], report.Server, t.Colon);
        Fact(md, t["scanId"], report.ScanId is null ? null : $"{report.ScanId} ({report.ScanStatus})", t.Colon);
        Fact(md, t["rules"], report.WcagVersion is null ? null : $"WCAG {report.WcagVersion} {report.WcagLevel}, {t["engine"]} {report.EngineVersion}", t.Colon);
        Fact(md, t["viewports"], report.Viewports.Count > 0 ? string.Join(", ", report.Viewports) : null, t.Colon);
        var pages = report.Summary.PagesChecked.ToString(CultureInfo.InvariantCulture);
        if (report.Summary.PagesNotChecked > 0)
        {
            pages += $" ({t.Format("pagesNotChecked", report.Summary.PagesNotChecked)})";
        }

        Fact(md, t["pages"], pages, t.Colon);
        var bySeverity = string.Join(", ", CliParser.Severities
            .Where(s => report.Summary.FailuresBySeverity.GetValueOrDefault(s) > 0)
            .Select(s => $"{report.Summary.FailuresBySeverity[s]} {t[s].ToLowerInvariant()}"));
        Fact(md, t["failures"], $"{report.Summary.Failures}{(bySeverity.Length > 0 ? $" ({bySeverity})" : string.Empty)}", t.Colon);
        Fact(md, t["needsReview"], report.Summary.NeedsReview.ToString(CultureInfo.InvariantCulture), t.Colon);
        if (report.Baseline is { } b)
        {
            Fact(md, t["baseline"], t.Format("baselineLine", b.File, b.NewFailures, b.KnownFailures, b.NotFound), t.Colon);
        }

        md.Append($"\n**{Text(t["result"])}:** {Text(TerminalSummary.Result(report, t))}\n");
        if (report.Summary.LimitReached)
        {
            md.Append($"\n{Text(t["limit"])}\n");
        }

        var failures = report.Issues.Where(i => i.Kind == ScanIssueKind.Violation).ToList();
        if (report.Baseline is null)
        {
            md.Append($"\n### {Text(t["failures"])}\n\n");
            if (failures.Count == 0)
            {
                md.Append($"{Text(t["noFailures"])}\n");
            }

            List(md, t, failures);
        }
        else
        {
            var fresh = failures.Where(i => i.New == true).ToList();
            md.Append($"\n### {Text(t["newFailures"])}{t.Colon}{fresh.Count}\n\n");
            if (fresh.Count == 0)
            {
                md.Append($"{Text(t["noNewFailures"])}\n");
            }

            List(md, t, fresh);
            var known = failures.Where(i => i.New == false).ToList();
            if (known.Count > 0)
            {
                // Collapsed: the known failures are not what the change is about.
                md.Append($"\n<details>\n<summary>{Html(t["knownFailures"])}{t.Colon}{known.Count}</summary>\n\n");
                List(md, t, known);
                md.Append("\n</details>\n");
            }
        }

        var notChecked = report.Pages.Where(p => p.Status != ScanPageStatus.Completed).ToList();
        if (notChecked.Count > 0)
        {
            md.Append($"\n### {Text(t["pagesHeading"])}, {Text(t.Format("pagesNotChecked", notChecked.Count))}\n\n");
            foreach (var page in notChecked.Take(MaxListed))
            {
                md.Append($"- {Code(page.Url)}: {Text(page.Problem ?? page.Reason?.ToString() ?? string.Empty)}\n");
            }
        }

        md.Append($"\n{Text(t["generated"])}\n");
        return md.ToString();
    }

    private static void List(StringBuilder md, CliTexts t, IReadOnlyList<CliIssue> issues)
    {
        var number = 0;
        foreach (var issue in issues.Take(MaxListed))
        {
            number++;
            md.Append($"{number}. **{Text(t[issue.Impact])}**{t.Colon}{Text(issue.Help)}  \n");
            var criteria = issue.Criteria.Count > 0
                ? $"{t["criteria"]} {string.Join("; ", issue.Criteria.Select(c => $"{c.Number} {c.Name} ({c.Level})"))}"
                : t["bestPractice"];
            var rule = issue.HelpUrl is { Length: > 0 } url && Uri.TryCreate(url, UriKind.Absolute, out var help) && help.Scheme is "https" or "http"
                ? $"[{Code(issue.RuleId)}]({help.AbsoluteUri.Replace(")", "%29", StringComparison.Ordinal)})"
                : Code(issue.RuleId);
            md.Append($"   {Text(t["rule"])}{t.Colon}{rule}. {Text(criteria)}. {Text(t.Format("elements", issue.OccurrenceCount, issue.Pages.Count))}.");
            if (issue.Example is { PageUrl: { } page } example)
            {
                md.Append($"  \n   {Text(t["example"])}{t.Colon}{Code(page)}{(example.Selector is { } selector ? $", {Code(selector)}" : string.Empty)}");
            }

            md.Append('\n');
        }

        if (issues.Count > MaxListed)
        {
            md.Append($"\n{Text(t.Format("moreInReport", issues.Count - MaxListed))}\n");
        }
    }

    private static void Fact(StringBuilder md, string name, string? value, string colon = ": ")
    {
        if (value is not null)
        {
            md.Append($"- {Text(name)}{colon}{Text(value)}\n");
        }
    }

    /// <summary>Text with Markdown and HTML characters escaped, so a page's words cannot change the layout.</summary>
    internal static string Text(string value)
    {
        var text = new StringBuilder(value.Length);
        foreach (var c in value.ReplaceLineEndings(" "))
        {
            if (c is '\\' or '`' or '*' or '_' or '[' or ']' or '<' or '>' or '#' or '|' or '~' or '!' or '&')
            {
                text.Append('\\');
            }

            text.Append(c);
        }

        return text.ToString();
    }

    /// <summary>Text inside an HTML element: only the characters HTML needs escaped, letters as they are.</summary>
    private static string Html(string value) =>
        value.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

    /// <summary>A code span long enough to hold any backticks in the value.</summary>
    internal static string Code(string value)
    {
        value = value.ReplaceLineEndings(" ");
        var longest = 0;
        var run = 0;
        foreach (var c in value)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        var pad = value.StartsWith('`') || value.EndsWith('`') ? " " : string.Empty;
        return $"{fence}{pad}{value}{pad}{fence}";
    }
}
