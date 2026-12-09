using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Audits;
using Eqlio.Core.Conformance;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Reports;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Accessibility conformance reports built by the worker's builder: an HTML page with no axe-core violations that
/// reflows to 320 CSS pixels in every language, and a tagged PDF checked against PDF/UA-1.
/// </summary>
[Collection(CrawlCollection.Name)]
public sealed class ConformanceReportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    [Theory]
    [InlineData("en", ConformanceEdition.International)]
    [InlineData("tr", ConformanceEdition.Eu)]
    [InlineData("de", ConformanceEdition.Section508)]
    public async Task The_report_is_an_accessible_page_in_its_language(string language, ConformanceEdition edition)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var (auditId, reportId) = await SeedAsync(db, language, edition);
        var built = await BuildAsync(db, auditId, reportId, language);

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        Assert.Contains("Example &lt;b&gt;Corp&lt;/b&gt; — ığüşöçİ", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.Contains("<p class=\"notice\" id=\"incomplete\">", html, StringComparison.Ordinal);
        await CheckHtmlAsync(html);
    }

    [Fact]
    public async Task A_report_is_also_a_tagged_pdf()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var (auditId, reportId) = await SeedAsync(db, "en", ConformanceEdition.International);
        var built = await BuildAsync(db, auditId, reportId, "en");

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var text = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)));
            Assert.Contains(Squeeze("Remarks and explanations"), text, StringComparison.Ordinal);
            Assert.Contains(Squeeze("This report is not complete"), text, StringComparison.Ordinal);
            Assert.Equal("Example <b>Corp</b> — ığüşöçİ Accessibility Conformance Report", pdf.Information.Title);
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("StructTreeRoot")));
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    private async Task<AuditReport> BuildAsync(EqlioDbContext db, Guid auditId, Guid reportId, string language)
    {
        var report = new AuditReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = auditId,
            ConformanceReportId = reportId,
            Kind = AuditReportKind.Conformance,
            Language = language,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.AuditReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await new AuditReportBuilder(db, fixture.Scanner, fixture.Evidence, TimeProvider.System, new TestOutputLogger<AuditReportBuilder>(output))
            .BuildAsync(report.Id, CancellationToken.None);
        var built = await db.AuditReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        Assert.True(built.Error is null, built.Error);
        Assert.Equal(ScanReportStatus.Ready, built.Status);
        return built;
    }

    /// <summary>A locked WCAG 2.2 AA audit of two pages and a report with every criterion decided, two of them not evaluated.</summary>
    private static async Task<(Guid Audit, Guid Report)> SeedAsync(EqlioDbContext db, string language, ConformanceEdition edition)
    {
        var scan = await CrawlFixture.QueueScanAsync(db, "https://example.com/");
        var now = DateTimeOffset.UtcNow;
        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = scan.ProjectId,
            Name = "Audit 2026",
            Date = new DateOnly(2026, 11, 30),
            WcagVersion = "2.2",
            WcagLevel = "AA",
            Auditor = "Ada Auditor",
            Status = AuditStatus.Completed,
            LockedAt = now,
            CreatedAt = now,
            UpdatedAt = now,
            SamplePages =
            [
                new AuditSamplePage { Position = 0, Url = "https://example.com/", Title = "Home", PageType = SamplePageType.Home, Reason = SamplePageReason.Suggested },
                new AuditSamplePage { Position = 1, Url = "https://example.com/contact", Title = "Contact", PageType = SamplePageType.Contact, Reason = SamplePageReason.Suggested },
            ],
        };
        db.Audits.Add(audit);
        db.AuditResults.Add(new AuditResult { AuditId = audit.Id, Criterion = "1.1.1", Outcome = AuditOutcome.Fail, UpdatedAt = now });

        var chapters = ConformanceCatalog.Chapters(edition, "2.2", "AA", language);
        var levels = Enum.GetValues<ConformanceLevel>().Where(l => l != ConformanceLevel.NotEvaluated).ToArray();
        var entries = chapters.Where(c => c.Id != "hardware").SelectMany(c => c.Criteria.Select(r => (c.Id, r.Number))).Select((key, i) =>
            new ConformanceEntry(
                key.Item1,
                key.Item2,
                i is 3 or 4 ? ConformanceLevel.NotEvaluated : levels[i % levels.Length],
                key.Item2 == "1.1.1" ? "The logo has no <i>text</i> alternative.\nIt will be fixed in 2027." : null)).ToList();
        var report = new ConformanceReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = audit.Id,
            Edition = edition,
            Language = language,
            CreatedAt = now,
            UpdatedAt = now,
            Content = new ConformanceContent
            {
                ProductName = "Example portal",
                ProductVersion = "2026.12",
                ProductDescription = "The public website at https://example.com/ with a very-long-address-that-has-to-wrap-at-narrow-widths/and/more/segments.",
                ReportDate = new DateOnly(2026, 12, 4),
                VendorName = "Example <b>Corp</b> — ığüşöçİ",
                ContactName = "Accessibility team",
                ContactEmail = "access@example.com",
                ContactUrl = "https://example.com/accessibility?a=1&b=2",
                AuthorName = "Ada Auditor",
                AuthorCompany = "Audit Ltd",
                Notes = "Covers the public pages only.",
                EvaluationMethods = "Manual audit with a keyboard and a screen reader on a sample of pages.",
                LegalDisclaimer = "Provided for information.",
                Chapters = edition is ConformanceEdition.Section508 or ConformanceEdition.International
                    ? [new ConformanceChapterEntry("hardware", true, "The product is a website.")]
                    : [],
                Entries = entries,
            },
        };
        db.ConformanceReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return (audit.Id, report.Id);
    }

    /// <summary>Opens the page as a browser would offline, then checks it with axe-core and at 320 CSS pixels.</summary>
    private async Task CheckHtmlAsync(string html)
    {
        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        var page = await context.NewPageAsync();
        var requests = new List<string>();
        page.Request += (_, request) => requests.Add(request.Url);
        await page.SetContentAsync(html);

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions
            {
                Type = "tag",
                Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"],
            },
        });
        foreach (var violation in result.Violations)
        {
            output.WriteLine($"{violation.Id}: {string.Join(", ", violation.Nodes.Select(n => n.Target?.ToString()))}");
        }

        Assert.Empty(result.Violations);
        Assert.Empty(requests);

        await page.SetViewportSizeAsync(320, 640);
        var overflow = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The report scrolls sideways by {overflow} px at 320 px.");
    }

    private static string Squeeze(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));
}
