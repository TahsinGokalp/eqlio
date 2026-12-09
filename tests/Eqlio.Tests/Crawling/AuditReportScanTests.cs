using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Reports;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Audit reports built by the worker's builder, checked in a real browser, by a PDF reader and by a PDF/UA validator.</summary>
[Collection(CrawlCollection.Name)]
public sealed class AuditReportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    public static TheoryData<string> Languages => new(Eqlio.Core.Localization.InterfaceLanguages.All);

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task An_audit_report_is_accessible_html_and_a_tagged_pdf_in_each_language(string language)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var auditId = await SeedAsync(db);
        var text = ReportText.For(language);
        // One language is built with the organisation's name and the installation's logo, an SVG cleaned of its script.
        var branded = language == "tr";
        if (branded)
        {
            await ReportBrandingCheck.SeedAsync(db, "Kurum logosu");
        }

        var report = new AuditReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = auditId,
            Language = language,
            InstallationUrl = "https://eqlio.example.org",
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

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        Assert.Contains(Encode(text["audit.notice", "2.2", "AA"]), html, StringComparison.Ordinal);
        Assert.Contains(Encode(text["audit.metNotShown", text.Number(52)]), html, StringComparison.Ordinal);
        Assert.Contains("Örnek Şirket — ığüşöçİ", html, StringComparison.Ordinal);
        // Text a person entered is shown as text, never as markup.
        Assert.Contains("&lt;button&gt; #menu", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<button>", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://eqlio.example.org/api/projects/", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://example.com/recording\"", html, StringComparison.Ordinal);
        // 1.4.3: the scan found nothing and nobody gave a result, so it is not evaluated, not passed.
        Assert.Matches(
            $"1\\.4\\.3[^<]*</th><td>{System.Text.RegularExpressions.Regex.Escape(Encode(text["audit.auto.Clean"]))}</td><td>[^<]*(<br>[^<]*)?</td><td class=\"status status-notevaluated\">",
            html);
        if (branded)
        {
            ReportBrandingCheck.AssertInHtml(html, "Kurum logosu", "image/svg+xml");
        }

        await CheckHtmlAsync(html);

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var pdfText = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)).Normalize(System.Text.NormalizationForm.FormKC));
            Assert.Contains(Squeeze(text["audit.results"]), pdfText, StringComparison.Ordinal);
            Assert.Contains(Squeeze(text["audit.status.NotEvaluated"]), pdfText, StringComparison.Ordinal);
            Assert.Equal(text["audit.title", "Örnek Şirket — ığüşöçİ"], pdf.Information.Title);
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("StructTreeRoot")));
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("Lang")));
        }

        if (branded)
        {
            ReportBrandingCheck.AssertInPdf(pdfPath, "Kurum logosu");
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    /// <summary>
    /// An audit against EN 301 549 V3.2.1 lists its clauses in the standard's order, with a clause checked by hand,
    /// and stays accessible HTML and a PDF/UA document in each language.
    /// </summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public async Task An_EN_301_549_audit_report_follows_the_clauses_in_each_language(string language)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var auditId = await SeedAsync(db);
        await db.Audits.Where(a => a.Id == auditId).ExecuteUpdateAsync(set => set
            .SetProperty(a => a.Standard, Eqlio.Core.Audits.Turkey.AuditStandard.En301549)
            .SetProperty(a => a.ChecklistVersion, "3.2.1")
            .SetProperty(a => a.WcagVersion, "2.1"));
        db.AuditResults.Add(new AuditResult { AuditId = auditId, Criterion = "12.1.1", Outcome = AuditOutcome.Fail, Note = "No accessibility page", UpdatedAt = DateTimeOffset.UtcNow });
        var report = new AuditReport { Id = Guid.CreateVersion7(), AuditId = auditId, Language = language, CreatedAt = DateTimeOffset.UtcNow };
        db.AuditReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await new AuditReportBuilder(db, fixture.Scanner, fixture.Evidence, TimeProvider.System, new TestOutputLogger<AuditReportBuilder>(output))
            .BuildAsync(report.Id, CancellationToken.None);
        var built = await db.AuditReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        Assert.True(built.Error is null, built.Error);

        var text = ReportText.For(language);
        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        Assert.Contains(Encode(text["audit.en.notice", "3.2.1", "2.1", "AA"]), html, StringComparison.Ordinal);
        Assert.Contains(Encode(text["audit.en.clause"]), html, StringComparison.Ordinal);
        var colon = text.Colon.TrimEnd();
        var contrast = html.IndexOf($">9.1.4.3{colon} WCAG 1.4.3 ", StringComparison.Ordinal);
        var parsing = html.IndexOf($">9.4.1.1{colon} WCAG 4.1.1 ", StringComparison.Ordinal);
        var manual = html.IndexOf(">12.1.1 ", StringComparison.Ordinal);
        Assert.True(contrast > 0 && contrast < parsing && parsing < manual, "Rows are not in clause order.");
        await CheckHtmlAsync(html);

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var pdfText = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)).Normalize(System.Text.NormalizationForm.FormKC));
            Assert.Contains(Squeeze(text["audit.en.clause"]), pdfText, StringComparison.Ordinal);
            Assert.Contains("12.1.1", pdfText, StringComparison.Ordinal);
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    /// <summary>
    /// An audit under the RGAA is reported in French in the referential's order, with its rates, as accessible HTML and
    /// a PDF/UA document; a finding whose rule names an RGAA test counts for that criterion.
    /// </summary>
    [Fact]
    public async Task An_RGAA_audit_report_is_French_accessible_html_and_a_tagged_pdf()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var auditId = await SeedAsync(db);
        await db.Audits.Where(a => a.Id == auditId).ExecuteUpdateAsync(set => set
            .SetProperty(a => a.Standard, Eqlio.Core.Audits.Turkey.AuditStandard.Rgaa)
            .SetProperty(a => a.ChecklistVersion, "4.1.2")
            .SetProperty(a => a.WcagVersion, "2.1"));
        await db.ScanIssues.ExecuteUpdateAsync(set => set.SetProperty(o => o.Tags, ["wcag111", "RGAAv4", "RGAA-1.1.1"]));
        var now = DateTimeOffset.UtcNow;
        foreach (var criterion in Eqlio.Core.Audits.France.Rgaa.Criteria)
        {
            db.AuditResults.Add(new AuditResult
            {
                AuditId = auditId,
                Criterion = criterion.Key,
                Outcome = criterion.Number switch { "1.1" => AuditOutcome.Fail, "3.2" => AuditOutcome.Pass, _ => AuditOutcome.NotApplicable },
                Note = criterion.Number == "1.1" ? "Le logo n'a pas d'alternative textuelle" : null,
                UpdatedAt = now,
            });
        }

        db.AuditEvidence.Add(new AuditEvidence { AuditId = auditId, Criterion = "RGAA-1.1", Kind = AuditEvidenceKind.Selector, Value = "header img", CreatedAt = now });
        var report = new AuditReport { Id = Guid.CreateVersion7(), AuditId = auditId, Language = "fr", CreatedAt = now };
        db.AuditReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await new AuditReportBuilder(db, fixture.Scanner, fixture.Evidence, TimeProvider.System, new TestOutputLogger<AuditReportBuilder>(output))
            .BuildAsync(report.Id, CancellationToken.None);
        var built = await db.AuditReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        Assert.True(built.Error is null, built.Error);

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        Assert.Contains("<html lang=\"fr\">", html, StringComparison.Ordinal);
        Assert.Contains("Pourcentage de critères RGAA respectés : 50\u202f%", html, StringComparison.Ordinal);
        Assert.Contains("Critère 1.1 : ", html, StringComparison.Ordinal);
        Assert.Contains("Le logo n&#39;a pas d&#39;alternative textuelle".Replace("&#39;", "'", StringComparison.Ordinal), html, StringComparison.Ordinal);
        Assert.Contains("1 problème(s) relevé(s) par les règles associées à ses tests", html, StringComparison.Ordinal);
        Assert.Contains("Licence Ouverte 2.0", html, StringComparison.Ordinal);
        await CheckHtmlAsync(html);

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var pdfText = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)).Normalize(System.Text.NormalizationForm.FormKC));
            Assert.Contains(Squeeze("Accessibilité du site"), pdfText, StringComparison.Ordinal);
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    /// <summary>
    /// A project whose scan failed 1.1.1 on the home page, and an audit of two pages with a failure, a pass, a result
    /// not applicable, and evidence of each kind.
    /// </summary>
    private static async Task<Guid> SeedAsync(EqlioDbContext db)
    {
        var scan = await CrawlFixture.QueueScanAsync(db, "https://example.com/");
        await db.Projects.Where(p => p.Id == scan.ProjectId).ExecuteUpdateAsync(set => set.SetProperty(p => p.Name, "Örnek Şirket — ığüşöçİ"));
        var now = DateTimeOffset.UtcNow;
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.Status, ScanStatus.Completed)
            .SetProperty(s => s.FinishedAt, now));
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        var issue = new Issue
        {
            ProjectId = scan.ProjectId,
            Fingerprint = Guid.NewGuid().ToString("N"),
            Signature = "image-alt img",
            RuleId = "image-alt",
            FirstSeenAt = now,
            LastSeenAt = now,
            LastScanId = scan.Id,
        };
        db.Issues.Add(issue);
        await db.SaveChangesAsync();
        db.ScanIssues.Add(new ScanIssue
        {
            ScanId = scan.Id,
            PageId = page.Id,
            IssueId = issue.Id,
            RuleId = "image-alt",
            Impact = "critical",
            Help = "Images must have alternative text",
            Tags = ["wcag111"],
            Viewports = ["desktop"],
            Selector = "img",
        });

        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = scan.ProjectId,
            Name = "Denetim — Aralık",
            Date = new DateOnly(2026, 12, 4),
            WcagVersion = "2.2",
            WcagLevel = "AA",
            Auditor = "Ayşe Yılmaz",
            Status = AuditStatus.InProgress,
            SampleScanId = scan.Id,
            CreatedAt = now,
            UpdatedAt = now,
            SamplePages =
            [
                new AuditSamplePage { Position = 0, Url = "https://example.com/", Title = "Home", PageType = SamplePageType.Home, Reason = SamplePageReason.Suggested },
                new AuditSamplePage { Position = 1, Url = "https://example.com/contact", Title = "İletişim", PageType = SamplePageType.Contact, Reason = SamplePageReason.Suggested },
            ],
        };
        db.Audits.Add(audit);
        db.AuditResults.AddRange(
            new AuditResult { AuditId = audit.Id, Criterion = "1.1.1", PageUrl = "https://example.com/", Outcome = AuditOutcome.Fail, Note = "Logo has no text alternative", UpdatedAt = now },
            new AuditResult { AuditId = audit.Id, Criterion = "2.4.2", Outcome = AuditOutcome.Pass, Note = "Every page has a title", UpdatedAt = now },
            new AuditResult { AuditId = audit.Id, Criterion = "1.2.1", Outcome = AuditOutcome.NotApplicable, UpdatedAt = now });
        db.AuditEvidence.AddRange(
            new AuditEvidence { AuditId = audit.Id, Criterion = "1.1.1", PageUrl = "https://example.com/", Kind = AuditEvidenceKind.Screenshot, Value = "logo.png", FilePath = "audits/x/y.png", ContentType = "image/png", CreatedAt = now },
            new AuditEvidence { AuditId = audit.Id, Criterion = "1.1.1", Kind = AuditEvidenceKind.Url, Value = "https://example.com/recording", Note = "Screen reader recording", CreatedAt = now },
            new AuditEvidence { AuditId = audit.Id, Criterion = "2.1.1", Kind = AuditEvidenceKind.Selector, Value = "<button> #menu", CreatedAt = now });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return audit.Id;
    }

    /// <summary>Opens the report as a browser would offline, then checks it with axe-core and at 320 CSS pixels.</summary>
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

    private static string Encode(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static string Squeeze(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));
}
