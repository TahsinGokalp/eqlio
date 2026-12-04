using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Reports;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The review report of the Turkish checklist, built by the worker's builder and checked in a real browser and as a PDF.</summary>
[Collection(CrawlCollection.Name)]
public sealed class TurkeyReviewReportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task The_review_report_is_accessible_turkish_html_and_a_tagged_pdf()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var auditId = await SeedAsync(db);
        var report = new AuditReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = auditId,
            Kind = AuditReportKind.Review,
            Language = "tr",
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
        Assert.Contains("<html lang=\"tr\">", html, StringComparison.Ordinal);
        Assert.Contains("Web Sitesi Erişilebilirlik İnceleme Raporu: Örnek Üniversitesi — ığüşöçİ", html, StringComparison.Ordinal);
        Assert.Contains("kurumun kendi inceleme komisyonunun", html, StringComparison.Ordinal);
        Assert.Contains("İzleme Planı", html, StringComparison.Ordinal);
        Assert.Contains("href=\"https://www.aile.gov.tr/media/325317/", html, StringComparison.Ordinal);
        Assert.Contains("V2.2.30.01", html, StringComparison.Ordinal);
        // The missing commission member and the untested required groups are named.
        Assert.Contains("en az üç üye gerekir", html, StringComparison.Ordinal);
        Assert.Contains("Şu zorunlu engel grupları için kullanıcı testi kaydedilmedi: işitme, ortopedik.", html, StringComparison.Ordinal);
        Assert.Contains("Uygulanamaz (atlandı)", html, StringComparison.Ordinal);
        Assert.Contains("NVDA 2025.3", html, StringComparison.Ordinal);
        // Text a person entered is shown as text, never as markup.
        Assert.Contains("&lt;img src=x&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        // No statement of conformance and no image, so no logo.
        foreach (var promise in new[] { "uyumludur", "tam uyum", "uygundur", "<svg" })
        {
            Assert.DoesNotContain(promise, html, StringComparison.OrdinalIgnoreCase);
        }

        await CheckHtmlAsync(html);

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var pdfText = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)).Normalize(System.Text.NormalizationForm.FormKC));
            Assert.Contains(Squeeze("Başarı kriterlerine göre yanıtlar"), pdfText, StringComparison.Ordinal);
            Assert.Contains(Squeeze("Örnek Üniversitesi — ığüşöçİ"), pdfText, StringComparison.Ordinal);
            Assert.Contains(Squeeze("Karşılanmadı"), pdfText, StringComparison.Ordinal);
            Assert.Equal("Web Sitesi Erişilebilirlik İnceleme Raporu: Örnek Üniversitesi — ığüşöçİ", pdf.Information.Title);
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("StructTreeRoot")));
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("Lang")));
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    /// <summary>
    /// An audit against the checklist with answers that meet, fail, skip and do not apply, two commission members and a
    /// test of each stage, the user test with a screen reader user only.
    /// </summary>
    private static async Task<Guid> SeedAsync(EqlioDbContext db)
    {
        var scan = await CrawlFixture.QueueScanAsync(db, "https://example.com/");
        var now = DateTimeOffset.UtcNow;
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.Status, ScanStatus.Completed)
            .SetProperty(s => s.FinishedAt, now));
        db.ScanPages.Add(new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Title = "Ana sayfa", Status = ScanPageStatus.Completed, Viewports = ["desktop"] });

        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = scan.ProjectId,
            Name = "2026 incelemesi",
            Date = new DateOnly(2026, 12, 4),
            WcagVersion = "2.2",
            WcagLevel = "A",
            Standard = AuditStandard.TurkeyLevelA,
            ChecklistVersion = TurkeyChecklist.CurrentVersion,
            Platform = AuditPlatform.Web,
            Institution = "Örnek Üniversitesi — ığüşöçİ",
            Auditor = "Ayşe Yılmaz",
            Status = AuditStatus.InProgress,
            SampleScanId = scan.Id,
            CreatedAt = now,
            UpdatedAt = now,
            SamplePages =
            [
                new AuditSamplePage { Position = 0, Url = "https://example.com/", Title = "Ana sayfa", PageType = SamplePageType.Home, Reason = SamplePageReason.Suggested },
            ],
        };
        db.Audits.Add(audit);
        db.AuditChecklistAnswers.AddRange(
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 1, Answer = ChecklistAnswer.Yes, UpdatedAt = now },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 2, Answer = ChecklistAnswer.Yes, UpdatedAt = now },
            new AuditChecklistAnswer
            {
                AuditId = audit.Id, Question = 3, Answer = ChecklistAnswer.No, Note = "Logo görselinde alternatif metin yok",
                Evidence = "https://example.com/ <img src=x>", UpdatedAt = now,
            },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 4, Answer = ChecklistAnswer.No, UpdatedAt = now },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 73, Answer = ChecklistAnswer.NotApplicable, Note = "Süre sınırı 20 saatten uzun", UpdatedAt = now },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 104, Answer = ChecklistAnswer.Yes, UpdatedAt = now },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 105, Answer = ChecklistAnswer.Yes, UpdatedAt = now },
            new AuditChecklistAnswer { AuditId = audit.Id, Question = 106, Answer = ChecklistAnswer.No, UpdatedAt = now });
        db.AuditCommissionMembers.AddRange(
            new AuditCommissionMember { AuditId = audit.Id, Position = 0, Name = "Ayşe Yılmaz", Title = "Daire Başkanı", Unit = "Bilgi İşlem", WebMobileUnit = true },
            new AuditCommissionMember { AuditId = audit.Id, Position = 1, Name = "Çağrı Öz", Unit = "Engelli Öğrenci Birimi" });
        db.AuditReviewTests.AddRange(
            new AuditReviewTest { AuditId = audit.Id, Stage = ReviewStage.Automated, Date = new DateOnly(2026, 12, 1), PerformedBy = "Ayşe Yılmaz", Tools = "Eqlio", CreatedAt = now },
            new AuditReviewTest { AuditId = audit.Id, Stage = ReviewStage.Manual, Date = new DateOnly(2026, 12, 2), PerformedBy = "Çağrı Öz", Tools = "Klavye", Result = "Menü klavyeyle açılmıyor", CreatedAt = now },
            new AuditReviewTest
            {
                AuditId = audit.Id, Stage = ReviewStage.User, Date = new DateOnly(2026, 12, 3), PerformedBy = "Katılımcı 1",
                DisabilityGroup = DisabilityGroup.Visual, AssistiveTechnology = "NVDA 2025.3", Result = "Başvuru formu tamamlandı", CreatedAt = now,
            });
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

    private static string Squeeze(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));
}
