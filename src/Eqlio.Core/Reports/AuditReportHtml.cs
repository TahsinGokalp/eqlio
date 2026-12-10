using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Europe;

namespace Eqlio.Core.Reports;

/// <summary>
/// Writes an audit report as one self-contained HTML file, in the style of the scan reports (<see cref="ReportHtml"/>):
/// a summary of the criteria by status, a table of every success criterion with the automated result, a person's
/// result, the status and the evidence, the sample pages and how the status is told. Everything entered by a person or
/// taken from the site is encoded as text.
/// </summary>
public static class AuditReportHtml
{
    /// <param name="installationUrl">The installation's address, for links to screenshots; without it they are named only.</param>
    /// <param name="brand">The organisation's name, logo and colour; none when not given.</param>
    /// <param name="userTests">The assistive technology and user test sessions; the section is left out when there are none.</param>
    public static RenderedReport Render(
        AuditTable table, string language, DateTimeOffset createdAt, string? installationUrl, ReportBrand? brand = null, UserTestSummary? userTests = null)
    {
        brand ??= ReportBrand.None;
        userTests ??= UserTestSummary.Empty;
        if (table.Standard == Audits.Turkey.AuditStandard.Rgaa)
        {
            // An audit under the RGAA is reported in the referential's order and in French only.
            return RgaaReportHtml.Render(table, createdAt, installationUrl, brand);
        }

        var text = ReportText.For(language);
        var writer = new ReportHtml.Writer();
        var title = text["audit.title", table.ProjectName];

        writer.Raw($"<!DOCTYPE html>\n<html lang=\"{text.Language}\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"").Raw(ReportBrand.ContentSecurityPolicy).Raw("\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(title).Raw("</title>\n<style>").Raw(ReportHtml.Style).Raw(Style).Raw(brand.Style()).Raw("</style>\n</head>\n<body>\n");
        brand.WriteHeader(writer);
        writer.Raw("<main>\n");

        writer.Raw("<h1>").Text(title).Raw("</h1>\n");
        writer.Raw("<p class=\"subtitle\">").Text(text["audit.subtitle", table.AuditName, Day(table.Date, text)]).Raw("</p>\n");
        writer.Raw("<p class=\"notice\">").Text(Notice(table, text)).Raw("</p>\n");

        writer.Raw("<nav aria-labelledby=\"contents\">\n<h2 id=\"contents\">").Text(text["contents"]).Raw("</h2>\n<ol>\n");
        var sections = new List<(string Id, string Key)> { ("summary", "summary") };
        if (table.Comparison is not null)
        {
            sections.Add(("comparison", "audit.comparison"));
        }

        sections.Add(("results", "audit.results"));
        if (table.Findings is { Count: > 0 })
        {
            sections.Add(("findings", "audit.findings"));
        }

        if (userTests.Sessions.Count > 0)
        {
            sections.Add(("user-tests", "audit.userTests"));
        }

        sections.AddRange([("sample", "audit.sample"), ("rules", "audit.rules")]);
        foreach (var (id, key) in sections)
        {
            writer.Raw("<li>").Link("#" + id, text[key]).Raw("</li>\n");
        }

        writer.Raw("</ol>\n</nav>\n");

        Summary(writer, table, text, createdAt);
        Comparison(writer, table, text);
        Results(writer, table, text, installationUrl);
        Findings(writer, table, text);
        UserTests(writer, userTests, text);
        Sample(writer, table, text);
        Rules(writer, table, text, installationUrl);

        writer.Raw("</main>\n<footer>\n<p>").Text(text["generatedBy"]).Raw(" ")
            .Text(Notice(table, text)).Raw("</p>\n");
        writer.Raw("<p>").Text(text["wcagCopyright"]).Raw("</p>\n</footer>\n</body>\n</html>\n");

        return new RenderedReport(writer.ToString(), title, writer.Links);
    }

    private static void Summary(ReportHtml.Writer writer, AuditTable table, ReportText text, DateTimeOffset createdAt)
    {
        writer.Raw("<section aria-labelledby=\"summary\">\n<h2 id=\"summary\">").Text(text["summary"]).Raw("</h2>\n<dl class=\"facts\">\n");
        Fact(writer, text["project"], table.ProjectName);
        Fact(writer, text["site"], table.SiteUrl);
        Fact(writer, text["audit.name"], table.AuditName);
        Fact(writer, text["audit.date"], Day(table.Date, text));
        Fact(writer, text["audit.auditor"], table.Auditor ?? text["audit.auditorNone"]);
        Fact(writer, text["standard"], En(table) is { } en
            ? Bitv(table)
                ? text["audit.bitv.standardValue", en.Version, table.WcagVersion, table.WcagLevel, BitvSteps.ListVersion]
                : text["audit.en.standardValue", en.Version, table.WcagVersion, table.WcagLevel]
            : text["standardValue", table.WcagVersion, table.WcagLevel]);
        Fact(writer, text["audit.state"], text["audit.state." + table.AuditStatus]);
        Fact(writer, text["audit.locked"], table.LockedAt is { } locked ? text.Date(locked) : text["audit.notLocked"]);
        Fact(writer, text["audit.pageCount"], text.Number(table.Pages.Count));
        Fact(writer, text["audit.scan"], table.ScanCreatedAt is { } scanned ? text["audit.scanValue", text.Date(scanned)] : text["audit.scanNone"]);
        Fact(writer, text["reportCreated"], text.Date(createdAt));
        writer.Raw("</dl>\n");

        var summary = table.Summary;
        writer.Raw("<table class=\"counts\">\n<caption>").Text(text["audit.statusTable"]).Raw("</caption>\n");
        writer.Raw("<thead>\n<tr><th scope=\"col\">").Text(text["audit.status"]).Raw("</th><th scope=\"col\">")
            .Text(text["audit.criteria"]).Raw("</th></tr>\n</thead>\n<tbody>\n");
        foreach (var (status, count) in new[]
        {
            (CriterionStatus.Passed, summary.Passed),
            (CriterionStatus.Failed, summary.Failed),
            (CriterionStatus.NotApplicable, summary.NotApplicable),
            (CriterionStatus.NotEvaluated, summary.NotEvaluated),
        })
        {
            writer.Raw("<tr><th scope=\"row\">").Text(text["audit.status." + status]).Raw("</th><td>").Text(text.Number(count)).Raw("</td></tr>\n");
        }

        writer.Raw("<tr class=\"total\"><th scope=\"row\">").Text(text["total"]).Raw("</th><td>").Text(text.Number(summary.Total))
            .Raw("</td></tr>\n</tbody>\n</table>\n");
        writer.Raw("<p>")
            .Text(summary.MetPercent is { } percent ? text["audit.metPercent", percent] : text["audit.metNotShown", text.Number(summary.NotEvaluated)])
            .Raw("</p>\n</section>\n");
    }

    private static void Results(ReportHtml.Writer writer, AuditTable table, ReportText text, string? installationUrl)
    {
        writer.Raw("<section aria-labelledby=\"results\">\n<h2 id=\"results\">").Text(text["audit.results"]).Raw("</h2>\n");
        var en = En(table);
        var bitv = Bitv(table);
        writer.Raw("<p>").Text(en is not null
            ? text[bitv ? "audit.bitv.resultsIntro" : "audit.en.resultsIntro", en.Version]
            : text["audit.resultsIntro", table.WcagVersion, table.WcagLevel]).Raw("</p>\n");
        if (en is not null)
        {
            writer.Raw("<p>").Text(text[bitv ? "audit.bitv.manualSteps" : "audit.en.manualClauses"]).Raw("</p>\n");
        }

        var caption = bitv ? "audit.bitv.resultsCaption" : en is not null ? "audit.en.resultsCaption" : "audit.resultsCaption";
        var first = bitv ? "audit.bitv.step" : en is not null ? "audit.en.clause" : "audit.criterion";
        writer.Raw("<table class=\"criteria-table\">\n<caption>").Text(text[caption])
            .Raw("</caption>\n<thead>\n<tr>");
        foreach (var key in new[] { first, "audit.automated", "audit.manual", "audit.status", "audit.evidence" })
        {
            writer.Raw("<th scope=\"col\">").Text(text[key]).Raw("</th>");
        }

        writer.Raw("</tr>\n</thead>\n<tbody>\n");
        foreach (var row in table.Criteria)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(Heading(table, row, text)).Raw("</th>");

            writer.Raw("<td>").Text(row.Automated == AutomatedStatus.Violations
                ? text["audit.auto.Violations", text.Number(row.Violations)]
                : text["audit.auto." + row.Automated]);
            if (row.NeedsReview > 0)
            {
                writer.Raw("<br>").Text(text["audit.needsReview", text.Number(row.NeedsReview)]);
            }

            writer.Raw("</td><td>").Text(text["audit.outcome." + row.Manual]);
            if (table.Pages.Count > 0)
            {
                writer.Raw("<br>").Text(text["audit.pagesValue",
                    text.Number(row.PagesChecked), text.Number(table.Pages.Count), text.Number(row.PagesFailed)]);
            }

            if (!string.IsNullOrWhiteSpace(row.Note))
            {
                writer.Raw("<br><span class=\"label\">").Text(text["audit.note"]).Raw(":</span> ").Text(row.Note);
            }

            if (row.CheckedBy is { Count: > 0 } checkedBy)
            {
                writer.Raw("<br>").Text(text["audit.checkedBy", string.Join(", ", checkedBy)]);
            }

            if (row.ReviewedBy is { } reviewedBy)
            {
                writer.Raw("<br>").Text(text["audit.reviewedBy", reviewedBy]);
            }

            writer.Raw($"</td><td class=\"status status-{row.Status.ToString().ToLowerInvariant()}\">")
                .Text(text["audit.status." + row.Status]).Raw("</td><td>");
            Evidence(writer, row.Evidence, text, installationUrl);
            writer.Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    /// <summary>For a retest round: the criteria by status in both rounds, what changed and how the carried-over findings stand.</summary>
    private static void Comparison(ReportHtml.Writer writer, AuditTable table, ReportText text)
    {
        if (table.Comparison is not { } comparison)
        {
            return;
        }

        writer.Raw("<section aria-labelledby=\"comparison\">\n<h2 id=\"comparison\">").Text(text["audit.comparison"]).Raw("</h2>\n");
        writer.Raw("<p>").Text(text["audit.comparisonIntro",
            text.Number(comparison.Round), comparison.PreviousName, Day(comparison.PreviousDate, text), text.Number(comparison.PreviousRound)]).Raw("</p>\n");
        writer.Raw("<table class=\"counts\">\n<caption>").Text(text["audit.comparisonCaption"]).Raw("</caption>\n<thead>\n<tr>");
        foreach (var key in new[] { "audit.status", "audit.comparisonBefore", "audit.comparisonAfter" })
        {
            writer.Raw("<th scope=\"col\">").Text(text[key]).Raw("</th>");
        }

        writer.Raw("</tr>\n</thead>\n<tbody>\n");
        foreach (var (status, before, after) in new[]
        {
            (CriterionStatus.Passed, comparison.Before.Passed, comparison.After.Passed),
            (CriterionStatus.Failed, comparison.Before.Failed, comparison.After.Failed),
            (CriterionStatus.NotApplicable, comparison.Before.NotApplicable, comparison.After.NotApplicable),
            (CriterionStatus.NotEvaluated, comparison.Before.NotEvaluated, comparison.After.NotEvaluated),
        })
        {
            writer.Raw("<tr><th scope=\"row\">").Text(text["audit.status." + status]).Raw("</th><td>").Text(text.Number(before))
                .Raw("</td><td>").Text(text.Number(after)).Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n<ul>\n");
        writer.Raw("<li>").Text(text["audit.comparisonCriteria",
            text.Number(comparison.CriteriaFixed), text.Number(comparison.CriteriaStillFailing), text.Number(comparison.CriteriaNewlyFailing)]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["audit.comparisonFindings",
            text.Number(comparison.FindingsFixed), text.Number(comparison.FindingsPersisting), text.Number(comparison.FindingsPending)]).Raw("</li>\n");
        writer.Raw("</ul>\n");

        if (comparison.Changes.Count == 0)
        {
            writer.Raw("<p>").Text(text["audit.comparisonNoChanges"]).Raw("</p>\n</section>\n");
            return;
        }

        var names = table.Criteria.ToDictionary(r => r.Number);
        writer.Raw("<table>\n<caption>").Text(text["audit.comparisonChanges"]).Raw("</caption>\n<thead>\n<tr>");
        foreach (var key in new[] { "audit.criterion", "audit.comparisonBefore", "audit.comparisonAfter" })
        {
            writer.Raw("<th scope=\"col\">").Text(text[key]).Raw("</th>");
        }

        writer.Raw("</tr>\n</thead>\n<tbody>\n");
        foreach (var change in comparison.Changes)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(names.TryGetValue(change.Number, out var row) ? Heading(table, row, text) : change.Number)
                .Raw("</th><td>").Text(text["audit.status." + change.Before]).Raw("</td><td>").Text(text["audit.status." + change.After])
                .Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    /// <summary>The findings the auditors recorded, criterion by criterion, with how a carried-over one stands now.</summary>
    private static void Findings(ReportHtml.Writer writer, AuditTable table, ReportText text)
    {
        if (table.Findings is not { Count: > 0 } findings)
        {
            return;
        }

        var names = table.Criteria.ToDictionary(r => r.Number);
        writer.Raw("<section aria-labelledby=\"findings\">\n<h2 id=\"findings\">").Text(text["audit.findings"]).Raw("</h2>\n");
        writer.Raw("<p>").Text(text["audit.findingsIntro"]).Raw("</p>\n");
        var position = 0;
        foreach (var finding in findings)
        {
            position++;
            writer.Raw("<h3>").Text(text["audit.findingHeading", text.Number(position), finding.Title]).Raw("</h3>\n<dl class=\"facts\">\n");
            Fact(writer, text["audit.criterion"], names.TryGetValue(finding.Criterion, out var row) ? Heading(table, row, text) : finding.Criterion);
            Fact(writer, text["audit.findingSeverity"], text["audit.severity." + finding.Severity]);
            Fact(writer, text["audit.findingUsers"], finding.AffectedUsers.Count == 0
                ? text["audit.findingNotGiven"]
                : string.Join(", ", finding.AffectedUsers.Select(u => text["audit.users." + u])));
            Fact(writer, text["audit.findingPages"], finding.Pages.Count == 0 ? text["audit.findingWholeSite"] : string.Join(", ", finding.Pages));
            if (!string.IsNullOrWhiteSpace(finding.StepsToReproduce))
            {
                Fact(writer, text["audit.findingSteps"], finding.StepsToReproduce);
            }

            if (!string.IsNullOrWhiteSpace(finding.Recommendation))
            {
                Fact(writer, text["audit.findingRecommendation"], finding.Recommendation);
            }

            if (finding.Retest is { } retest)
            {
                Fact(writer, text["audit.findingRetest"], text["audit.retest." + retest]);
            }

            writer.Raw("</dl>\n");
        }

        writer.Raw("</section>\n");
    }

    internal static void Evidence(ReportHtml.Writer writer, IReadOnlyList<AuditTableEvidence> evidence, ReportText text, string? installationUrl)
    {
        if (evidence.Count == 0)
        {
            writer.Text(text["audit.noEvidence"]);
            return;
        }

        writer.Raw("<ul class=\"evidence\">\n");
        foreach (var item in evidence)
        {
            var kind = text["audit.evidence." + item.Kind];
            writer.Raw("<li>");
            switch (item.Kind)
            {
                case AuditEvidenceKind.Screenshot when installationUrl is not null && item.FilePath is not null:
                    writer.Link(installationUrl.TrimEnd('/') + item.FilePath, $"{kind}{text.Colon}{item.Value}");
                    break;
                case AuditEvidenceKind.Url:
                    writer.Text(kind).Raw(text.Colon).Link(item.Value, item.Value);
                    break;
                case AuditEvidenceKind.Selector:
                    writer.Text(kind).Raw(text.Colon + "<code>").Text(item.Value).Raw("</code>");
                    break;
                default:
                    writer.Text($"{kind}{text.Colon}{item.Value}");
                    break;
            }

            if (item.PageUrl is not null)
            {
                writer.Raw(" (").Text(text["audit.evidenceOn", item.PageUrl]).Raw(")");
            }

            if (!string.IsNullOrWhiteSpace(item.Note))
            {
                writer.Raw("<br>").Text(item.Note);
            }

            writer.Raw("</li>\n");
        }

        writer.Raw("</ul>\n");
    }

    /// <summary>
    /// The coverage of assistive technology and browser combinations, then each session with its tasks. Testers are
    /// numbered unless the report was asked to name them; a disability category is shown only with recorded consent.
    /// </summary>
    private static void UserTests(ReportHtml.Writer writer, UserTestSummary userTests, ReportText text)
    {
        if (userTests.Sessions.Count == 0)
        {
            return;
        }

        writer.Raw("<section aria-labelledby=\"user-tests\">\n<h2 id=\"user-tests\">").Text(text["audit.userTests"]).Raw("</h2>\n");
        writer.Raw("<p>").Text(text["audit.userTestsIntro"]).Raw("</p>\n");
        writer.Raw("<p>").Text(text["audit.userTestsPrivacy"]).Raw("</p>\n");

        writer.Raw("<table class=\"coverage\">\n<caption>").Text(text["audit.coverageCaption"]).Raw("</caption>\n<thead>\n<tr>");
        foreach (var key in new[]
        {
            "audit.ut.assistiveTechnology", "audit.ut.browser", "audit.ut.system", "audit.ut.sessions",
            "audit.ut.outcome.Completed", "audit.ut.outcome.Struggled", "audit.ut.outcome.NotCompleted", "audit.ut.outcome.None",
        })
        {
            writer.Raw("<th scope=\"col\">").Text(text[key]).Raw("</th>");
        }

        writer.Raw("</tr>\n</thead>\n<tbody>\n");
        foreach (var row in userTests.Coverage)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(Technology(row.AssistiveTechnology, row.AssistiveTechnologyName, null, text)).Raw("</th>");
            writer.Raw("<td>").Text(row.Browser ?? text["audit.ut.notGiven"]).Raw("</td>");
            writer.Raw("<td>").Text(row.OperatingSystem ?? text["audit.ut.notGiven"]).Raw("</td>");
            foreach (var count in new[] { row.Sessions, row.Completed, row.Struggled, row.NotCompleted, row.NotTried })
            {
                writer.Raw("<td>").Text(text.Number(count)).Raw("</td>");
            }

            writer.Raw("</tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n");

        var position = 0;
        foreach (var session in userTests.Sessions)
        {
            position++;
            var tester = session.Tester ?? text["audit.ut.testerNumber", session.Number];
            writer.Raw("<h3>").Text(text["audit.ut.sessionHeading", position, tester]).Raw("</h3>\n<dl class=\"facts\">\n");
            Fact(writer, text["audit.date"], Day(session.Date, text));
            Fact(writer, text["audit.ut.kind"], text[session.Participant ? "audit.ut.participant" : "audit.ut.expert"]);
            if (session.DisabilityCategory is { } category)
            {
                Fact(writer, text["audit.ut.category"], text["audit.ut.category." + category]);
            }

            Fact(writer, text["audit.ut.assistiveTechnology"],
                Technology(session.AssistiveTechnology, session.AssistiveTechnologyName, session.AssistiveTechnologyVersion, text));
            Fact(writer, text["audit.ut.browser"], session.Browser ?? text["audit.ut.notGiven"]);
            Fact(writer, text["audit.ut.system"], session.OperatingSystem ?? text["audit.ut.notGiven"]);
            Fact(writer, text["audit.ut.device"], session.Device ?? text["audit.ut.notGiven"]);
            if (!string.IsNullOrWhiteSpace(session.Observations))
            {
                Fact(writer, text["audit.ut.observations"], session.Observations);
            }

            writer.Raw("</dl>\n");
            if (session.Tasks.Count == 0)
            {
                continue;
            }

            writer.Raw("<table class=\"tasks\">\n<caption>").Text(text["audit.ut.tasksCaption", position]).Raw("</caption>\n<thead>\n<tr>");
            foreach (var key in new[] { "audit.ut.task", "audit.ut.result", "audit.ut.observation" })
            {
                writer.Raw("<th scope=\"col\">").Text(text[key]).Raw("</th>");
            }

            writer.Raw("</tr>\n</thead>\n<tbody>\n");
            foreach (var task in session.Tasks)
            {
                writer.Raw("<tr><th scope=\"row\">").Text(task.Title).Raw("</th><td>")
                    .Text(text["audit.ut.outcome." + (task.Outcome?.ToString() ?? "None")]).Raw("</td><td>")
                    .Text(task.Observation ?? string.Empty).Raw("</td></tr>\n");
            }

            writer.Raw("</tbody>\n</table>\n");
        }

        writer.Raw("</section>\n");
    }

    private static string Technology(AssistiveTechnologyKind kind, string? name, string? version, ReportText text)
    {
        var label = text["audit.ut.at." + kind];
        var product = string.Join(' ', new[] { name, version }.Where(v => !string.IsNullOrWhiteSpace(v)));
        return product.Length == 0 ? label : $"{label}: {product}";
    }

    private static void Sample(ReportHtml.Writer writer, AuditTable table, ReportText text)
    {
        writer.Raw("<section aria-labelledby=\"sample\">\n<h2 id=\"sample\">").Text(text["audit.sample"]).Raw("</h2>\n");
        if (table.Pages.Count == 0)
        {
            writer.Raw("<p>").Text(text["audit.sampleEmpty"]).Raw("</p>\n</section>\n");
            return;
        }

        writer.Raw("<p>").Text(text["audit.sampleIntro"]).Raw("</p>\n");
        writer.Raw("<table class=\"pages\">\n<caption>").Text(text["audit.sampleCaption"]).Raw("</caption>\n<thead>\n<tr>");
        writer.Raw("<th scope=\"col\">").Text(text["address"]).Raw("</th><th scope=\"col\">").Text(text["audit.pageType"])
            .Raw("</th></tr>\n</thead>\n<tbody>\n");
        foreach (var page in table.Pages)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(page.Url);
            if (!string.IsNullOrWhiteSpace(page.Title))
            {
                writer.Raw("<br><span class=\"page-title\">").Text(text["pageTitle"]).Raw(text.Colon).Text(page.Title).Raw("</span>");
            }

            writer.Raw("</th><td>").Text(text["audit.type." + page.PageType]).Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    private static void Rules(ReportHtml.Writer writer, AuditTable table, ReportText text, string? installationUrl)
    {
        writer.Raw("<section aria-labelledby=\"rules\">\n<h2 id=\"rules\">").Text(text["audit.rules"]).Raw("</h2>\n<ol>\n");
        foreach (var key in new[] { "audit.rule1", "audit.rule2", "audit.rule3", "audit.rule4", "audit.rule5" })
        {
            writer.Raw("<li>").Text(text[key]).Raw("</li>\n");
        }

        writer.Raw("</ol>\n<h3>").Text(text["method"]).Raw("</h3>\n<ul>\n");
        writer.Raw("<li>").Text(Notice(table, text)).Raw("</li>\n");
        if (En(table) is { } en)
        {
            if (Bitv(table))
            {
                writer.Raw("<li>").Text(text["audit.bitv.source", BitvSteps.ListVersion, BitvSteps.Checked, en.Version, en.SourceUrl, BitvSteps.LawUrl])
                    .Raw("</li>\n");
                writer.Raw("<li>").Text(text["audit.bitv.noSeal"]).Raw("</li>\n");
            }

            writer.Raw("<li>").Text(text["audit.en.source", en.Version, en.Published, en.SourceUrl]).Raw(" ")
                .Text(en.OfficialJournal is { } act ? text["audit.en.cited", act] : text["audit.en.notCited"]).Raw("</li>\n");
        }

        writer.Raw("<li>").Text(text["audit.limitSample"]).Raw("</li>\n");
        writer.Raw("<li>").Text(text["audit.limitAutomated"]).Raw("</li>\n");
        if (installationUrl is not null && table.Criteria.Any(r => r.Evidence.Any(e => e.Kind == AuditEvidenceKind.Screenshot)))
        {
            writer.Raw("<li>").Text(text["audit.limitScreenshots"]).Raw("</li>\n");
        }

        if (table.LockedAt is null)
        {
            writer.Raw("<li>").Text(text["audit.limitOpen"]).Raw("</li>\n");
        }

        writer.Raw("</ul>\n</section>\n");
    }

    /// <summary>The EN 301 549 version of an audit against that standard or under BITV 2.0.</summary>
    private static En301549Version? En(AuditTable table) =>
        table.Standard is Audits.Turkey.AuditStandard.En301549 or Audits.Turkey.AuditStandard.Bitv
            ? En301549.Find(table.StandardVersion) ?? En301549.Default
            : null;

    private static bool Bitv(AuditTable table) => table.Standard == Audits.Turkey.AuditStandard.Bitv;

    private static string Notice(AuditTable table, ReportText text) =>
        En(table) is { } en
            ? text[Bitv(table) ? "audit.bitv.notice" : "audit.en.notice", en.Version, table.WcagVersion, table.WcagLevel]
            : text["audit.notice", table.WcagVersion, table.WcagLevel];

    /// <summary>
    /// A row's heading: the criterion, for EN 301 549 the clause with the criterion it requires, and under BITV 2.0 the
    /// test step with its clause and criterion, or with its paragraph of BITV 2.0.
    /// </summary>
    private static string Heading(AuditTable table, AuditTableRow row, ReportText text)
    {
        if (row.Step is { } step && En(table) is { } en)
        {
            var found = BitvSteps.Find(en, row.Number);
            return found?.Law is { } law ? text["audit.bitv.lawHeading", step, row.Name, law]
                : found?.Wcag is { } wcag ? text["audit.bitv.webHeading", step, row.Name, row.Clause ?? string.Empty, wcag, row.Level]
                : text["audit.bitv.manualHeading", step, row.Name];
        }

        return row.Clause is null ? text["criterionHeading", row.Number, row.Name, row.Level]
            : row.Level.Length == 0 ? text["audit.en.manualHeading", row.Clause, row.Name]
            : text["audit.en.clauseHeading", row.Clause, row.Number, row.Name, row.Level];
    }

    private static string Day(DateOnly date, ReportText text) => date.ToString(text.DayPattern, text.Culture);

    private static void Fact(ReportHtml.Writer writer, string term, string value) =>
        writer.Raw("<dt>").Text(term).Raw("</dt><dd>").Text(value).Raw("</dd>\n");

    /// <summary>
    /// Additions to the scan report's styles for the criteria table. The table stays a table on narrow screens, so its
    /// header cells keep naming each cell; long text wraps inside its cell.
    /// </summary>
    internal const string Style = """
        .criteria-table th[scope="row"] { width: 28%; }
        .evidence { margin: 0; padding-left: 1.1rem; }
        .status { font-weight: bold; }
        """;
}
