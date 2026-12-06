using System.Text;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Reports;

/// <summary>A link of the report: where it goes and the text it is read as.</summary>
public sealed record ReportLink(string Href, string Text);

/// <summary>The report as one HTML document, and its links in document order (for the PDF's link descriptions).</summary>
public sealed record RenderedReport(string Html, string Title, IReadOnlyList<ReportLink> Links);

/// <summary>
/// Writes a scan report as one self-contained HTML file: no script, no external style sheet, font or image, so it
/// opens offline and prints the same everywhere. Everything that comes from a scanned site (addresses, titles, markup)
/// is encoded as text. The same document is printed to the PDF, so its headings, lists and tables, with header cells,
/// become the PDF's structure.
/// </summary>
public static class ReportHtml
{
    /// <summary>Affected pages listed for each issue; the rest are counted.</summary>
    public const int PagesPerIssue = 20;


    public static RenderedReport Render(ReportData data)
    {
        var text = ReportText.For(data.Language);
        var writer = new Writer();
        var title = text["title", data.ProjectName];

        writer.Raw($"<!DOCTYPE html>\n<html lang=\"{text.Language}\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"").Raw(ReportBrand.ContentSecurityPolicy).Raw("\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(title).Raw("</title>\n<style>").Raw(Style).Raw(data.Brand.Style()).Raw("</style>\n</head>\n<body>\n");
        data.Brand.WriteHeader(writer);
        writer.Raw("<main>\n");

        writer.Raw("<h1>").Text(title).Raw("</h1>\n");
        writer.Raw("<p class=\"subtitle\">").Text(text["subtitle", data.StartUrl]).Raw("</p>\n");
        writer.Raw("<p class=\"notice\">").Text(text["notice"]).Raw("</p>\n");

        var sections = new List<(string Id, string Heading)>();
        if (data.AiSummary is not null)
        {
            sections.Add(("ai-summary", text["aiSummary"]));
        }

        sections.AddRange(
        [
            ("summary", text["summary"]),
            ("issues", text["issuesByCriterion"]),
        ]);
        if (data.BestPractices.Count > 0)
        {
            sections.Add(("best-practices", text["bestPractices"]));
        }

        sections.Add(("pages", text["pages"]));
        sections.Add(("method", text["method"]));

        writer.Raw("<nav aria-labelledby=\"contents\">\n<h2 id=\"contents\">").Text(text["contents"]).Raw("</h2>\n<ol>\n");
        foreach (var (id, heading) in sections)
        {
            writer.Raw("<li>").Link("#" + id, heading).Raw("</li>\n");
        }

        writer.Raw("</ol>\n</nav>\n");

        if (data.AiSummary is { } aiSummary)
        {
            AiSummary(writer, aiSummary, text);
        }

        Summary(writer, data, text);
        Issues(writer, data, text);
        if (data.BestPractices.Count > 0)
        {
            writer.Raw("<section aria-labelledby=\"best-practices\">\n<h2 id=\"best-practices\">").Text(text["bestPractices"]).Raw("</h2>\n");
            writer.Raw("<p>").Text(text["bestPracticesIntro"]).Raw("</p>\n");
            IssueList(writer, data, data.BestPractices, text, headingLevel: 3, text["bestPractices"]);

            writer.Raw("</section>\n");
        }

        Pages(writer, data, text);
        Method(writer, data, text);

        writer.Raw("</main>\n<footer>\n<p>").Text(text["generatedBy"]).Raw(" ").Text(text["notice"]).Raw("</p>\n");
        writer.Raw("<p>").Text(text["wcagCopyright"]).Raw("</p>\n</footer>\n</body>\n</html>\n");

        return new RenderedReport(writer.ToString(), title, writer.Links);
    }

    /// <summary>
    /// The AI summary, marked as written by AI. Its section headings, which the model was asked to write on lines of
    /// their own, become headings; every other line is a paragraph. Everything is written as text.
    /// </summary>
    private static void AiSummary(Writer writer, ReportSummary summary, ReportText text)
    {
        writer.Raw("<section aria-labelledby=\"ai-summary\" class=\"ai-summary\">\n<h2 id=\"ai-summary\">").Text(text["aiSummary"]).Raw("</h2>\n");
        writer.Raw("<p class=\"ai-label\">").Text(text["aiSummaryLabel", summary.Model, text.Date(summary.CreatedAt)]).Raw("</p>\n");
        var headings = Ai.Summary.SummaryPrompt.Headings(text.Language);
        foreach (var line in summary.Text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            var bare = trimmed.Trim('#', '*', ' ').TrimEnd(':').Trim();
            if (headings.Contains(bare, StringComparer.OrdinalIgnoreCase))
            {
                writer.Raw("<h3>").Text(bare).Raw("</h3>\n");
            }
            else
            {
                writer.Raw("<p>").Text(trimmed).Raw("</p>\n");
            }
        }

        writer.Raw("</section>\n");
    }

    private static void Summary(Writer writer, ReportData data, ReportText text)
    {
        writer.Raw("<section aria-labelledby=\"summary\">\n<h2 id=\"summary\">").Text(text["summary"]).Raw("</h2>\n<dl class=\"facts\">\n");
        Fact(writer, text["project"], data.ProjectName);
        Fact(writer, text["site"], data.StartUrl);
        Fact(writer, text["scope"], data.Mode switch
        {
            ScanMode.Site => text["scopeSite"],
            ScanMode.Flow => text["scopeFlow"],
            _ => text["scopePage"],
        });
        Fact(writer, text["standard"], text["standardValue", data.WcagVersion, data.WcagLevel]);
        Fact(writer, text["viewports"], string.Join(", ", data.Viewports.Select(v => text[v])));
        Fact(writer, text["scanStarted"], text.Date(data.ScanStartedAt));
        if (data.ScanFinishedAt is { } finished)
        {
            Fact(writer, text["scanFinished"], text.Date(finished));
        }

        Fact(writer, text["scanStatus"], text["status." + data.Status]);
        Fact(writer, text["pagesChecked"], text["pagesCheckedValue", text.Number(data.CheckedPageCount), text.Number(data.Pages.Count)]);
        Fact(writer, text["reportCreated"], text.Date(data.CreatedAt));
        Fact(writer, text["reportDetail"], text["detail." + data.Detail]);
        writer.Raw("</dl>\n");
        if (data.LimitReached)
        {
            writer.Raw("<p>").Text(text["limitReached"]).Raw("</p>\n");
        }

        writer.Raw("<h3>").Text(text["score"]).Raw("</h3>\n");
        writer.Raw("<p class=\"score\">")
            .Text(data.Score.Value is { } value ? text["scoreValue", value] : text["scoreNone"])
            .Raw("</p>\n");
        writer.Raw("<p>").Text(text["scoreNote"]).Raw("</p>\n");
        writer.Raw("<p>").Text(text["scoreHow", data.Score.Version]).Raw("</p>\n");

        var counts = data.Score.Issues;
        writer.Raw("<table class=\"counts\">\n<caption>").Text(text["severityTable"]).Raw("</caption>\n");
        writer.Raw("<thead>\n<tr><th scope=\"col\">").Text(text["severity"]).Raw("</th><th scope=\"col\">").Text(text["count"]).Raw("</th></tr>\n</thead>\n<tbody>\n");
        foreach (var (key, count) in new[] { ("critical", counts.Critical), ("serious", counts.Serious), ("moderate", counts.Moderate), ("minor", counts.Minor) })
        {
            writer.Raw("<tr><th scope=\"row\">").Text(text[key]).Raw("</th><td>").Text(text.Number(count)).Raw("</td></tr>\n");
        }

        writer.Raw("<tr class=\"total\"><th scope=\"row\">").Text(text["total"]).Raw("</th><td>")
            .Text(text.Number(counts.Critical + counts.Serious + counts.Moderate + counts.Minor)).Raw("</td></tr>\n");
        writer.Raw("</tbody>\n</table>\n<ul>\n");
        writer.Raw("<li>").Text(text["needsReviewCount"]).Raw(text.Colon).Text(text.Number(data.NeedsReviewCount)).Raw("</li>\n");
        writer.Raw("<li>").Text(text["bestPracticeCount"]).Raw(text.Colon).Text(text.Number(data.BestPractices.Count)).Raw("</li>\n");
        writer.Raw("<li>").Text(text["leftOutCount"]).Raw(text.Colon).Text(text.Number(data.LeftOutCount)).Raw("</li>\n");
        writer.Raw("</ul>\n");
        Changes(writer, data.Changes, text);
        writer.Raw("</section>\n");
    }

    /// <summary>A short summary of what changed since the scan before.</summary>
    private static void Changes(Writer writer, ReportChanges? changes, ReportText text)
    {
        if (changes is null)
        {
            return;
        }

        writer.Raw("<h3>").Text(text["changes"]).Raw("</h3>\n");
        if (!changes.Compared)
        {
            writer.Raw("<p>").Text(text["changesNothingBefore"]).Raw("</p>\n");
            return;
        }

        writer.Raw("<p>")
            .Text(changes.EarlierScanAt is { } at ? text["changesComparedWith", text.Date(at)] : text["changesEarlierDeleted"])
            .Raw("</p>\n<ul class=\"changes\">\n");
        foreach (var (key, count) in new[]
        {
            ("changesCommonPages", changes.CommonPageCount),
            ("changesNew", changes.New),
            ("changesReopened", changes.Reopened),
            ("changesFixed", changes.Fixed),
            ("changesRecurring", changes.Recurring),
        })
        {
            writer.Raw("<li>").Text(text[key]).Raw(text.Colon).Text(text.Number(count)).Raw("</li>\n");
        }

        writer.Raw("</ul>\n<p>").Text(text["changesNote"]).Raw("</p>\n");
    }

    private static void Issues(Writer writer, ReportData data, ReportText text)
    {
        writer.Raw("<section aria-labelledby=\"issues\">\n<h2 id=\"issues\">").Text(text["issuesByCriterion"]).Raw("</h2>\n");
        if (data.Issues.Count == 0)
        {
            writer.Raw("<p>").Text(text["noIssues"]).Raw("</p>\n</section>\n");
            return;
        }

        writer.Raw("<p>").Text(text["issuesIntro"]).Raw("</p>\n");
        var byCriterion = data.Issues
            .GroupBy(issue => issue.Criteria.FirstOrDefault() ?? string.Empty)
            .OrderBy(group => group.Key.Length == 0 ? 1 : 0)
            .ThenBy(group => group.Key, Comparer<string>.Create((a, b) => a.Length == 0 || b.Length == 0 ? 0 : WcagCatalog.CompareNumbers(a, b)));
        foreach (var group in byCriterion)
        {
            var criterion = WcagCatalog.Find(group.Key);
            var id = "c-" + (criterion?.Number.Replace('.', '-') ?? "other");
            writer.Raw($"<section aria-labelledby=\"{id}\">\n<h3 id=\"{id}\">");
            if (criterion is null)
            {
                writer.Text(group.Key);
            }
            else
            {
                writer.Text(text["criterionHeading", criterion.Number, criterion.Name(text.Language), criterion.Level]);
            }

            writer.Raw("</h3>\n<p>").Text(text["issueCountInCriterion", text.Number(group.Count())]);
            if (criterion?.UnderstandingUrl is { } understanding)
            {
                writer.Raw(" · ").Link(understanding, text["criterionLink", criterion.Number]);
            }

            writer.Raw("</p>\n");
            IssueList(writer, data, [.. group], text, headingLevel: 4, criterion?.Number ?? group.Key);

            writer.Raw("</section>\n");
        }

        writer.Raw("</section>\n");
    }

    /// <summary>The issues of one group: each with its details in a full report, one table row each in a summary.</summary>
    private static void IssueList(
        Writer writer, ReportData data, IReadOnlyList<ReportIssue> issues, ReportText text, int headingLevel, string group)
    {
        if (data.Detail == ReportDetail.Full)
        {
            foreach (var issue in issues)
            {
                Issue(writer, data, issue, text, headingLevel);
            }

            return;
        }

        writer.Raw("<table class=\"issues\">\n<caption>").Text(text["issueTableCaption", group]).Raw("</caption>\n<thead>\n<tr>");
        writer.Raw("<th scope=\"col\">").Text(text["issueColumn"]).Raw("</th>");
        writer.Raw("<th scope=\"col\">").Text(text["impact"]).Raw("</th>");
        writer.Raw("<th scope=\"col\">").Text(text["foundOn"]).Raw("</th>");
        writer.Raw("<th scope=\"col\">").Text(text["helpColumn"]).Raw("</th></tr>\n</thead>\n<tbody>\n");
        foreach (var issue in issues)
        {
            var help = RuleTexts.Help(text.Language, issue.RuleId, issue.Help);
            writer.Raw("<tr><th scope=\"row\">").Text(help.Text, help.Lang).Raw("<br><code>").Text(issue.RuleId).Raw("</code></th>");
            writer.Raw("<td>").Text(text[issue.Impact.ToString().ToLowerInvariant()]).Raw("</td>");
            writer.Raw("<td>").Text(text["foundOnValue", text.Number(issue.PageUrls.Count), text.Number(issue.Occurrences)]).Raw("</td><td>");
            if (HasHelpLink(data, issue))
            {
                HelpLink(writer, data, issue, text);
            }
            else
            {
                writer.Text("–");
            }

            writer.Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n");
    }

    private static bool HasHelpLink(ReportData data, ReportIssue issue) =>
        RuleTexts.HelpPageUrl(data.InstallationUrl, issue.RuleId) is not null || issue.HelpUrl is not null;

    /// <summary>The rule's help page in the installation when it has one; otherwise the engine's page, which is in English.</summary>
    private static void HelpLink(Writer writer, ReportData data, ReportIssue issue, ReportText text)
    {
        if (RuleTexts.HelpPageUrl(data.InstallationUrl, issue.RuleId) is { } helpPage)
        {
            writer.Link(helpPage, text["helpPageLink", issue.RuleId]);
        }
        else if (issue.HelpUrl is not null)
        {
            writer.Link(issue.HelpUrl, text["enginePageLink", issue.RuleId], hreflang: "en");
        }
    }

    private static void Issue(Writer writer, ReportData data, ReportIssue issue, ReportText text, int headingLevel)
    {
        var sub = headingLevel + 1;
        var help = RuleTexts.Help(text.Language, issue.RuleId, issue.Help);
        writer.Raw("<article class=\"issue\">\n");
        writer.Raw($"<h{headingLevel}>").Text(help.Text, help.Lang).Raw($"</h{headingLevel}>\n<dl class=\"facts\">\n");
        writer.Raw("<dt>").Text(text["rule"]).Raw("</dt><dd><code>").Text(issue.RuleId).Raw("</code></dd>\n");
        Fact(writer, text["impact"], text[issue.Impact.ToString().ToLowerInvariant()]);
        if (issue.Criteria.Count > 0)
        {
            Fact(writer, text["criteria"], string.Join(", ", issue.Criteria.Select(number =>
                WcagCatalog.Find(number) is { } c ? $"{c.Number} {c.Name(text.Language)} ({c.Level})" : number)));
        }

        Fact(writer, text["foundOn"], text["foundOnValue", text.Number(issue.PageUrls.Count), text.Number(issue.Occurrences)]);
        Fact(writer, text["foundAt"], string.Join(", ", issue.Viewports.Select(v => text[v])));
        writer.Raw("</dl>\n");

        if (!string.IsNullOrWhiteSpace(issue.Description))
        {
            var description = RuleTexts.Description(text.Language, issue.RuleId, issue.Description);
            writer.Raw("<p><span class=\"label\">").Text(text["ruleHelp"]).Raw(":</span> ").Text(description.Text, description.Lang).Raw("</p>\n");
        }

        if (HasHelpLink(data, issue))
        {
            writer.Raw("<p>");
            HelpLink(writer, data, issue, text);
            writer.Raw("</p>\n");
        }

        const int pagesShown = PagesPerIssue;
        writer.Raw($"<h{sub}>").Text(text["affectedPages"]).Raw($"</h{sub}>\n<ul class=\"urls\">\n");
        foreach (var url in issue.PageUrls.Take(pagesShown))
        {
            writer.Raw("<li>").Text(url).Raw("</li>\n");
        }

        writer.Raw("</ul>\n");
        if (issue.PageUrls.Count > pagesShown)
        {
            writer.Raw("<p>").Text(text["morePages", text.Number(issue.PageUrls.Count - pagesShown)]).Raw("</p>\n");
        }

        if (issue.Samples.Count == 0)
        {
            writer.Raw("</article>\n");
            return;
        }

        writer.Raw($"<h{sub}>").Text(text["samples"]).Raw($"</h{sub}>\n<ol class=\"samples\">\n");
        foreach (var sample in issue.Samples)
        {
            writer.Raw("<li>\n<p>").Text(text["sampleOn", sample.PageUrl]);
            if (sample.Viewports.Count > 0)
            {
                writer.Raw(" (").Text(string.Join(", ", sample.Viewports.Select(v => text[v]))).Raw(")");
            }

            writer.Raw("</p>\n");
            if (!string.IsNullOrEmpty(sample.Selector))
            {
                writer.Raw("<p><span class=\"label\">").Text(text["selector"]).Raw(":</span> <code>").Text(sample.Selector).Raw("</code></p>\n");
            }

            if (string.IsNullOrEmpty(sample.Html))
            {
                writer.Raw("<p>").Text(text["noMarkup"]).Raw("</p>\n");
            }
            else
            {
                writer.Raw("<p class=\"label\">").Text(text["markup"]).Raw(":</p>\n<pre><code>").Text(sample.Html).Raw("</code></pre>\n");
            }

            writer.Raw("</li>\n");
        }

        writer.Raw("</ol>\n</article>\n");
    }

    private static void Pages(Writer writer, ReportData data, ReportText text)
    {
        writer.Raw("<section aria-labelledby=\"pages\">\n<h2 id=\"pages\">").Text(text["pages"]).Raw("</h2>\n");
        writer.Raw("<p>").Text(text["pagesIntro"]).Raw("</p>\n");
        writer.Raw("<table class=\"pages\">\n<caption>").Text(text["pagesCaption"]).Raw("</caption>\n<thead>\n<tr>");
        writer.Raw("<th scope=\"col\">").Text(text["address"]).Raw("</th>");
        writer.Raw("<th scope=\"col\">").Text(text["result"]).Raw("</th>");
        writer.Raw("<th scope=\"col\">").Text(text["count"]).Raw("</th></tr>\n</thead>\n<tbody>\n");
        foreach (var page in data.Pages)
        {
            var result = text["page." + page.Status];
            // Why the page was not checked, or at which screen sizes it could not be, one line each.
            var notes = new List<string>();
            if (page.Status == ScanPageStatus.Completed)
            {
                foreach (var viewport in data.Viewports.Where(v => page.Viewports is { Count: > 0 } checkedAt && !checkedAt.Contains(v)))
                {
                    var missed = page.ViewportProblems?.FirstOrDefault(p => p.Viewport == viewport);
                    notes.Add(missed is null
                        ? text["notCheckedAt", text[viewport]]
                        : text["notCheckedAtBecause", text[viewport], text.Problem(missed.Problem, null)]);
                }
            }
            else if (page.Problem is not null || (page.Reason is null && !string.IsNullOrEmpty(page.Error)))
            {
                notes.Add(text.Problem(page.Problem, page.Error));
            }
            else if (page.Reason is { } reason)
            {
                result += text.Colon + text["reason." + reason, page.HttpStatus];
            }

            writer.Raw("<tr><th scope=\"row\">").Text(page.Url);
            if (!string.IsNullOrWhiteSpace(page.Title))
            {
                writer.Raw("<br><span class=\"page-title\">").Text(text["pageTitle"]).Raw(text.Colon).Text(page.Title).Raw("</span>");
            }

            writer.Raw("</th><td>").Text(result);
            foreach (var note in notes)
            {
                writer.Raw("<br>").Text(note);
            }

            writer.Raw("</td><td>")
                .Text(page.Status == ScanPageStatus.Completed ? text.Number(page.IssueCount) : "–")
                .Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    private static void Method(Writer writer, ReportData data, ReportText text)
    {
        var all = WcagCatalog.For(data.WcagVersion, data.WcagLevel).Count();
        writer.Raw("<section aria-labelledby=\"method\">\n<h2 id=\"method\">").Text(text["method"]).Raw("</h2>\n");
        var engine = data.EngineVersion is { Length: > 0 } version ? text["engineVersion", version] : string.Empty;
        writer.Raw("<p>").Text(text["methodHow", engine, data.WcagVersion, data.WcagLevel]).Raw("</p>\n");
        writer.Raw("<p>").Text(text["methodLimits"]).Raw("</p>\n<ul>\n");
        writer.Raw("<li>").Text(text["notice"]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["limitAutomated", text.Number(all), data.WcagVersion, data.WcagLevel,
            text.Number(data.ManualCriteria.Count), text.Number(data.PartialCriteriaCount)]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["limitReview", text.Number(data.NeedsReviewCount)]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["limitStatus"]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["limitPages"]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["limitLanguage"]).Raw("</li>\n");
        if (data.Detail == ReportDetail.Summary)
        {
            writer.Raw("<li>").Text(text["limitSummary"]).Raw("</li>\n");
        }

        if (data.InstallationUrl is { } installation &&
            data.Issues.Concat(data.BestPractices).Any(issue => RuleTexts.HelpPageUrl(installation, issue.RuleId) is not null))
        {
            writer.Raw("<li>").Text(text["limitHelpPages", installation]).Raw("</li>\n");
        }
        writer.Raw("<li>").Text(text["limitScreenshots"]).Raw("</li>\n");
        writer.Raw("</ul>\n");

        if (data.ManualCriteria.Count > 0)
        {
            writer.Raw("<h3>").Text(text["manualHeading"]).Raw("</h3>\n");
            writer.Raw("<p>").Text(text["manualIntro", data.WcagVersion, data.WcagLevel]).Raw("</p>\n<ul class=\"criteria\">\n");
            foreach (var criterion in data.ManualCriteria)
            {
                writer.Raw("<li>").Text($"{criterion.Number} {criterion.Name(text.Language)} ({criterion.Level})").Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }

        writer.Raw("</section>\n");
    }

    private static void Fact(Writer writer, string term, string value) =>
        writer.Raw("<dt>").Text(term).Raw("</dt><dd>").Text(value).Raw("</dd>\n");

    /// <summary>
    /// Print and screen styles. Colours meet 4.5:1 on white; nothing depends on colour alone. The page itself has no
    /// background colour: the browser would print it as a fill that is neither content nor marked as an artifact. The page reflows to
    /// 320 CSS pixels: long addresses and markup wrap instead of scrolling sideways.
    /// </summary>
    internal const string Style = """
        :root { color: #1a1a1a; font-family: "Liberation Sans", "DejaVu Sans", Arial, Helvetica, sans-serif; font-size: 100%; line-height: 1.5; }
        body { margin: 0; padding: 1.5rem 1rem; }
        main, footer { max-width: 60rem; margin: 0 auto; }
        h1 { font-size: 1.9rem; line-height: 1.2; margin: 0 0 .5rem; }
        h2 { font-size: 1.5rem; margin: 2.5rem 0 .75rem; padding-top: .5rem; border-top: 2px solid #1a1a1a; }
        h3 { font-size: 1.25rem; margin: 2rem 0 .5rem; }
        h4 { font-size: 1.1rem; margin: 1.5rem 0 .5rem; }
        h5, h6 { font-size: 1rem; margin: 1rem 0 .25rem; }
        h1, h2, h3, h4, h5, h6 { break-after: avoid; page-break-after: avoid; overflow-wrap: anywhere; }
        p, li, dd, dt, td, th, caption { overflow-wrap: anywhere; }
        a { color: #0b4fa8; text-decoration: underline; }
        a:focus-visible { outline: 3px solid #1a1a1a; outline-offset: 2px; }
        code, pre { font-family: "Liberation Mono", "DejaVu Sans Mono", Consolas, monospace; font-size: .9rem; }
        pre { white-space: pre-wrap; overflow-wrap: anywhere; background: #f3f3f3; border: 1px solid #6b6b6b; padding: .5rem; margin: .25rem 0 .75rem; }
        .subtitle { font-size: 1.1rem; margin: 0 0 1rem; overflow-wrap: anywhere; }
        .notice { border: 2px solid #1a1a1a; padding: .75rem 1rem; font-weight: bold; }
        .ai-label { border-left: 4px solid #1a1a1a; padding: .25rem .75rem; font-style: italic; }
        .score { font-size: 1.5rem; font-weight: bold; margin: .25rem 0; }
        .label { font-weight: bold; }
        .facts { display: grid; grid-template-columns: minmax(8rem, max-content) 1fr; gap: .25rem 1rem; margin: .5rem 0 1rem; }
        .facts dt { font-weight: bold; }
        .facts dd { margin: 0; }
        .issue { border-top: 1px solid #6b6b6b; margin-top: 1.5rem; }
        .urls { padding-left: 1.25rem; }
        .samples { padding-left: 1.25rem; }
        table { border-collapse: collapse; margin: .75rem 0 1rem; width: 100%; }
        table.counts { width: auto; min-width: 16rem; }
        caption { text-align: left; font-weight: bold; padding-bottom: .25rem; }
        th, td { border: 1px solid #6b6b6b; padding: .35rem .5rem; text-align: left; vertical-align: top; }
        thead th { background: #e8e8e8; }
        tbody th { font-weight: normal; }
        .total th, .total td { font-weight: bold; }
        .pages th[scope="row"] { width: 60%; }
        .issues th[scope="row"] { width: 45%; }
        .page-title { color: #404040; }
        footer { margin-top: 3rem; padding-top: .5rem; border-top: 1px solid #6b6b6b; font-size: .9rem; }
        @media (max-width: 30rem) { .facts { grid-template-columns: 1fr; } .facts dd { margin-bottom: .5rem; } }
        @page { size: A4; margin: 16mm 14mm; }
        @media print {
          body { padding: 0; }
          main, footer { max-width: none; }
          h2 { break-before: page; page-break-before: always; border-top: 0; }
          nav + section h2 { break-before: auto; page-break-before: auto; }
          .issue, tr, pre { break-inside: avoid-page; }
          pre { background: none; }
        }
        """;

    internal sealed class Writer
    {
        private readonly StringBuilder _html = new(64 * 1024);

        public List<ReportLink> Links { get; } = [];

        public Writer Raw(string html)
        {
            _html.Append(html);
            return this;
        }

        /// <summary>
        /// Text, with only the characters that mean something in HTML escaped; other characters stay as they are,
        /// since the file is UTF-8.
        /// </summary>
        public Writer Text(string? value)
        {
            foreach (var c in value ?? string.Empty)
            {
                _ = c switch
                {
                    '&' => _html.Append("&amp;"),
                    '<' => _html.Append("&lt;"),
                    '>' => _html.Append("&gt;"),
                    '"' => _html.Append("&quot;"),
                    _ => _html.Append(c),
                };
            }

            return this;
        }

        /// <summary>A link to a section of the report, or to an <c>http</c> or <c>https</c> address; anything else is shown as text.</summary>
        public Writer Link(string href, string label, string? hreflang = null)
        {
            var safe = href.StartsWith('#') ||
                       (Uri.TryCreate(href, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));
            if (!safe)
            {
                return Text(label);
            }

            _html.Append("<a href=\"");
            Text(href);
            _html.Append('"');
            if (hreflang is not null)
            {
                _html.Append(" hreflang=\"").Append(hreflang).Append('"');
            }

            _html.Append('>');
            Text(label);
            _html.Append("</a>");
            Links.Add(new ReportLink(href, label));
            return this;
        }

        /// <summary>Text in a <c>span</c> marked with <paramref name="lang"/> when it is not in the report's language.</summary>
        public Writer Text(string value, string? lang)
        {
            if (lang is null)
            {
                return Text(value);
            }

            _html.Append("<span lang=\"").Append(lang).Append("\">");
            Text(value);
            _html.Append("</span>");
            return this;
        }

        public override string ToString() => _html.ToString();
    }
}
