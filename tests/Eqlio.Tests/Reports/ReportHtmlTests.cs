using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Reports;

public sealed class ReportHtmlTests
{
    [Fact]
    public void Every_language_has_the_same_texts()
    {
        var english = ReportText.English.Keys.Order().ToList();
        Assert.Equal(english, ReportText.Turkish.Keys.Order());
        Assert.Equal(english, ReportText.German.Keys.Order());
    }

    [Fact]
    public void Markup_from_the_site_is_shown_as_text_and_only_web_links_are_links()
    {
        var hostile = "<script>alert(1)</script><img src=x onerror=alert(2)>";
        var report = ReportHtml.Render(Data("tr", new ReportIssue(
            1, "image-alt", Severity.Critical, "Images must have alternative text", "\"quoted\" & <b>bold</b>",
            "javascript:alert(3)", ["1.1.1"], ["https://example.com/ü?a=1&b=<2>"], 1, ["desktop"],
            [new ReportElement("https://example.com/ü?a=1&b=<2>", "img[onerror]", hostile, ["desktop"])])));

        Assert.DoesNotContain("<script>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", report.Html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", report.Html, StringComparison.Ordinal);
        Assert.Contains("https://example.com/ü?a=1&amp;b=&lt;2&gt;", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("javascript:", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(report.Links, link => link.Href.StartsWith("javascript", StringComparison.Ordinal));

        // Self-contained: no script, and nothing to fetch.
        Assert.DoesNotMatch(@"<[^>]*\s(src|srcset|data)=", report.Html);
        Assert.DoesNotMatch("<(link|script|iframe|object|embed)\\b", report.Html);
        Assert.Contains("<html lang=\"tr\">", report.Html, StringComparison.Ordinal);
        Assert.Contains("<span lang=\"en\">Images must have alternative text</span>", report.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_report_says_it_is_an_automated_check_and_lists_issues_under_their_first_criterion()
    {
        var report = ReportHtml.Render(Data("en", new ReportIssue(
            1, "link-name", Severity.Serious, "Links must have discernible text", null, null, ["2.4.4", "4.1.2"],
            ["https://example.com/"], 2, ["desktop", "mobile"], [])));

        Assert.Contains(ReportText.English["notice"], report.Html, StringComparison.Ordinal);
        Assert.Contains("<h3 id=\"c-2-4-4\">2.4.4 Link Purpose (In Context) (level A)</h3>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"c-4-1-2\"", report.Html, StringComparison.Ordinal);
        Assert.Contains("2.4.4 Link Purpose (In Context) (A), 4.1.2 Name, Role, Value (A)", report.Html, StringComparison.Ordinal);
        Assert.Contains(new ReportLink("#summary", "Summary"), report.Links);
        Assert.Contains(report.Links, link => link.Href == "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context");
        Assert.DoesNotContain("conformant", report.Html, StringComparison.OrdinalIgnoreCase);
    }

    private static ReportData Data(string language, params ReportIssue[] issues) => new()
    {
        Language = language,
        ProjectName = "Example",
        StartUrl = "https://example.com/",
        Mode = ScanMode.Site,
        Status = ScanStatus.Completed,
        WcagVersion = "2.2",
        WcagLevel = "AA",
        Viewports = ["desktop", "mobile"],
        EngineVersion = "4.11.0",
        ScanStartedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
        ScanFinishedAt = new DateTimeOffset(2026, 12, 1, 10, 5, 0, TimeSpan.Zero),
        CreatedAt = new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero),
        Score = new ScanScore(37, AccessibilityScore.Version, new SeverityCounts(1, 0, 0, 0)),
        Pages = [new ReportPage("https://example.com/", ScanPageStatus.Completed, null, 200, "Home", issues.Length)],
        Issues = issues,
        BestPractices = [],
        ManualCriteria = [.. WcagCatalog.For("2.2", "AA").Where(c => c.Automation == WcagAutomation.Manual)],
        PartialCriteriaCount = 3,
    };
}
