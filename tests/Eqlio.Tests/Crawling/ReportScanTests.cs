using System.Diagnostics;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using UglyToad.PdfPig;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Scan reports built from a real scan, checked in a real browser, by a PDF reader and by a PDF/UA validator.</summary>
[Collection(CrawlCollection.Name)]
public sealed class ReportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    public static TheoryData<string, string, string> Languages => new()
    {
        { "en", "Issues by success criterion", "Non-text Content" },
        { "tr", "Başarı ölçütüne göre sorunlar", "Metin Dışı İçerik" },
        { "de", "Probleme nach Erfolgskriterium", "Nicht-Text-Inhalt" },
        { "fr", "Problèmes par critère de succès", "Contenu non textuel" },
        { "es", "Problemas por criterio de conformidad", "Contenido no textual" },
        { "it", "Problemi per criterio di successo", "Contenuti non testuali" },
        { "pl", "Problemy według kryteriów sukcesu", "Treść nietekstowa" },
        { "pt", "Problemas por critério de sucesso", "Conteúdo não textual" },
        { "nl", "Problemen per succescriterium", "Niet-tekstuele content" },
    };

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task A_report_is_accessible_offline_html_and_a_tagged_pdf_in_each_language(string language, string heading, string criterion)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/shared/1"));
        // Turkish letters in data from the site and the project, not only in the report's own text.
        await db.Projects.Where(p => p.Id == scan.ProjectId).ExecuteUpdateAsync(set => set.SetProperty(p => p.Name, "Örnek Şirket — ığüşöçİ"));
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        // A page that could not be loaded: the report gives the reason in its own language.
        var timeout = ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", 30));
        db.ScanPages.Add(new ScanPage
        {
            ScanId = scan.Id,
            Url = Site.Url("/slow"),
            Sequence = 10_000,
            Status = ScanPageStatus.Failed,
            Reason = ScanPageReason.LoadFailed,
            Error = timeout.Message,
            Problem = timeout,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        // One language is built with the organisation's name and logos: the project's own logo replaces the installation's.
        var branded = language == "de";
        if (branded)
        {
            await ReportBrandingCheck.SeedAsync(db, "Logo des Amts", scan.ProjectId, "Logo des Portals");
        }

        var report = await BuildAsync(db, scan.Id, language, installationUrl: "https://eqlio.example.org");
        Assert.Equal(ScanReportStatus.Ready, report.Status);
        Assert.True(report.IssueCount >= 12, $"{report.IssueCount} issues listed.");
        var timeoutText = ReportText.For(language).Problem(timeout, null);

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(report.HtmlPath)!);
        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        Assert.Contains(heading, html, StringComparison.Ordinal);
        Assert.Contains(criterion, html, StringComparison.Ordinal);
        Assert.Contains("Örnek Şirket — ığüşöçİ", html, StringComparison.Ordinal);
        Assert.Contains(ReportText.For(language)["notice"], html, StringComparison.Ordinal);
        Assert.Contains(timeoutText, html, StringComparison.Ordinal);
        // Rule names and descriptions in the report's language: nothing is left in English. Rules with a help page link it.
        if (language != "en")
        {
            Assert.DoesNotContain("<span lang=\"en\">", html, StringComparison.Ordinal);
        }

        Assert.Contains("href=\"https://eqlio.example.org/rules/image-alt/help\"", html, StringComparison.Ordinal);
        if (branded)
        {
            ReportBrandingCheck.AssertInHtml(html, "Logo des Portals", "image/png");
            Assert.DoesNotContain("Logo des Amts", html, StringComparison.Ordinal);
        }
        else
        {
            Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        }

        await CheckHtmlAsync(html, language);

        var pdfPath = fixture.Evidence.Resolve(report.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var text = string.Join("\n", pdf.GetPages().Select(page => page.Text));
            Assert.Contains(Squeeze(heading), Squeeze(text), StringComparison.Ordinal);
            Assert.Contains(Squeeze("Örnek Şirket — ığüşöçİ"), Squeeze(text), StringComparison.Ordinal);
            // The PDF's text has ligatures ("ﬁ") where the font has them.
            Assert.Contains(Squeeze(timeoutText), Squeeze(text.Normalize(System.Text.NormalizationForm.FormKC)), StringComparison.Ordinal);
            Assert.Equal(ReportText.For(language)["title", "Örnek Şirket — ığüşöçİ"], pdf.Information.Title);
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("StructTreeRoot")));
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("Lang")));
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("Metadata")));
        }

        if (branded)
        {
            ReportBrandingCheck.AssertInPdf(pdfPath, "Logo des Portals");
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    [Fact]
    public async Task A_report_of_500_issues_is_built_in_reasonable_time()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, "https://example.com/");
        var occurrences = await SeedAsync(db, scan, issueCount: 500, pageCount: 100);

        var watch = Stopwatch.StartNew();
        var report = await BuildAsync(db, scan.Id, "tr");
        watch.Stop();

        Assert.Equal(ScanReportStatus.Ready, report.Status);
        Assert.Equal(500, report.IssueCount);
        output.WriteLine(
            $"500 issues, {occurrences} occurrences on 100 pages: total {watch.ElapsedMilliseconds} ms, " +
            $"HTML {report.HtmlMilliseconds} ms ({report.HtmlBytes / 1024} KiB), PDF {report.PdfMilliseconds} ms ({report.PdfBytes / 1024} KiB)");
        Assert.True(watch.Elapsed < TimeSpan.FromMinutes(3), $"Building took {watch.Elapsed}.");

        var pdfPath = fixture.Evidence.Resolve(report.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            output.WriteLine($"PDF pages: {pdf.NumberOfPages}");
        }

        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }

        // The summary of the same scan lists the same issues on far fewer pages, and is still a valid PDF/UA file.
        watch.Restart();
        var summary = await BuildAsync(db, scan.Id, "tr", ReportDetail.Summary);
        watch.Stop();
        Assert.Equal(500, summary.IssueCount);
        var summaryPath = fixture.Evidence.Resolve(summary.PdfPath)!;
        int fullPages, summaryPages;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            fullPages = pdf.NumberOfPages;
        }

        using (var pdf = PdfDocument.Open(summaryPath))
        {
            summaryPages = pdf.NumberOfPages;
        }

        output.WriteLine(
            $"Summary: total {watch.ElapsedMilliseconds} ms, HTML {summary.HtmlBytes / 1024} KiB, PDF {summary.PdfBytes / 1024} KiB, " +
            $"{summaryPages} pages (full report {fullPages} pages)");
        Assert.True(summaryPages * 5 < fullPages, $"Summary {summaryPages} pages, full report {fullPages}.");
        await CheckHtmlAsync(await File.ReadAllTextAsync(fixture.Evidence.Resolve(summary.HtmlPath)!));
        Assert.True(summary.PdfBytes * 5 < report.PdfBytes, $"Summary {summary.PdfBytes} bytes, full report {report.PdfBytes}.");

        if (await VeraPdf.ValidateAsync(summaryPath) is { } summaryValidation)
        {
            output.WriteLine(summaryValidation.Output);
            Assert.True(summaryValidation.Passed, summaryValidation.Output);
        }
    }

    [Fact]
    public async Task A_report_is_built_once()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/a"));
        var report = await QueueReportAsync(db, scan.Id, "en");
        await db.ScanReports.Where(r => r.Id == report.Id).ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, ScanReportStatus.Ready));

        await Builder(db).BuildAsync(report.Id, CancellationToken.None);

        Assert.Null((await db.ScanReports.AsNoTracking().FirstAsync(r => r.Id == report.Id)).HtmlPath);
    }

    /// <summary>Opens the report as a browser would offline, then checks it with axe-core and at 320 CSS pixels.</summary>
    private async Task CheckHtmlAsync(string html, string? language = null)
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
        if (language is not null && Environment.GetEnvironmentVariable("EQLIO_REPORT_SCREENSHOTS") is { Length: > 0 } screenshotDirectory)
        {
            Directory.CreateDirectory(screenshotDirectory);
            await page.ScreenshotAsync(new() { Path = Path.Combine(screenshotDirectory, $"report-{language}-320.png"), FullPage = true });
        }

        var overflow = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The report scrolls sideways by {overflow} px at 320 px.");
    }

    private async Task<ScanReport> BuildAsync(
        EqlioDbContext db, Guid scanId, string language, ReportDetail detail = ReportDetail.Full, string? installationUrl = null)
    {
        var report = await QueueReportAsync(db, scanId, language, detail, installationUrl);
        await Builder(db).BuildAsync(report.Id, CancellationToken.None);
        var built = await db.ScanReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        Assert.True(built.Error is null, built.Error);
        return built;
    }

    private ReportBuilder Builder(EqlioDbContext db) =>
        new(db, fixture.Scanner, fixture.Evidence, TimeProvider.System, new TestOutputLogger<ReportBuilder>(output));

    private static async Task<ScanReport> QueueReportAsync(
        EqlioDbContext db, Guid scanId, string language, ReportDetail detail = ReportDetail.Full, string? installationUrl = null)
    {
        var report = new ScanReport
        {
            Id = Guid.CreateVersion7(),
            ScanId = scanId,
            Language = language,
            Detail = detail,
            InstallationUrl = installationUrl,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.ScanReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return report;
    }

    /// <summary>
    /// A finished scan of <paramref name="pageCount"/> pages with <paramref name="issueCount"/> issues of a handful of
    /// rules; issue <c>i</c> is found on <c>i % 20 + 1</c> pages, with markup of a realistic length.
    /// </summary>
    private static async Task<int> SeedAsync(EqlioDbContext db, Scan scan, int issueCount, int pageCount)
    {
        string[][] criteria = [["1.1.1"], ["1.4.3"], ["4.1.2"], ["1.3.1"], ["2.4.4", "4.1.2"], ["2.5.8"], []];
        string[] impacts = ["critical", "serious", "moderate", "minor"];
        var rules = criteria.Select((c, i) => new EngineRule
        {
            EngineVersion = "report-test",
            RuleId = $"rule-{i}",
            Impact = impacts[i % 4],
            BestPractice = c.Length == 0,
            EnabledByDefault = true,
            Help = $"Elements must pass rule {i}",
            Description = $"Ensures elements pass rule {i}",
            HelpUrl = $"https://example.org/rules/rule-{i}",
            Criteria = c,
        }).ToList();
        db.Add(new RuleCatalog { EngineVersion = "report-test", CreatedAt = DateTimeOffset.UtcNow, Rules = rules });

        var pages = Enumerable.Range(0, pageCount).Select(n => new ScanPage
        {
            ScanId = scan.Id,
            Url = $"https://example.com/section-{n / 10}/page-{n}",
            Sequence = n,
            Status = ScanPageStatus.Completed,
            Title = $"Sayfa {n} — ğüşıöç",
            Viewports = ["desktop"],
        }).ToList();
        db.ScanPages.AddRange(pages);
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.Status, ScanStatus.Completed)
            .SetProperty(s => s.EngineVersion, "report-test")
            .SetProperty(s => s.FinishedAt, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        var count = 0;
        var markup = "<div class=\"card\"><a href=\"/products/item\"><img src=\"/images/item.png\" class=\"thumbnail\"></a>" +
                     string.Concat(Enumerable.Repeat("<span>Ürün açıklaması</span>", 8)) + "</div>";
        for (var i = 0; i < issueCount; i++)
        {
            var rule = rules[i % rules.Count];
            var fingerprint = IssueFingerprint.Compute(rule.RuleId, $"issue-{i}", null);
            var issue = new Issue
            {
                ProjectId = scan.ProjectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                RuleId = rule.RuleId,
                FirstSeenAt = DateTimeOffset.UtcNow,
                LastSeenAt = DateTimeOffset.UtcNow,
                LastScanId = scan.Id,
            };
            foreach (var page in pages.Take(i % 20 + 1))
            {
                issue.Occurrences.Add(new ScanIssue
                {
                    ScanId = scan.Id,
                    PageId = page.Id,
                    RuleId = rule.RuleId,
                    EngineRuleId = rule.Id,
                    Impact = rule.Impact,
                    Help = rule.Help,
                    Viewports = ["desktop"],
                    Selector = $"#main > .card:nth-child({i})",
                    Html = markup,
                });
                count++;
            }

            db.Issues.Add(issue);
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return count;
    }

    /// <summary>Text from the PDF without spaces: the reader puts words of one line together differently.</summary>
    private static string Squeeze(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));
}

/// <summary>
/// The veraPDF validator, run from its container image with the PDF/UA-1 profile. Returns null when Docker is not
/// there to run it (the tests' database needs Docker too, so in practice it always runs). Set
/// <c>EQLIO_KEEP_REPORTS</c> to a directory to keep a copy of every validated report there for a closer look.
/// </summary>
public static class VeraPdf
{
    public const string Image = "verapdf/cli:v1.30.4";

    public sealed record Result(bool Passed, string Output);

    public static async Task<Result?> ValidateAsync(string pdfPath)
    {
        if (Environment.GetEnvironmentVariable("EQLIO_KEEP_REPORTS") is { Length: > 0 } keep)
        {
            File.Copy(pdfPath, Path.Combine(keep, Path.GetFileName(pdfPath)), overwrite: true);
            File.Copy(Path.ChangeExtension(pdfPath, "html"), Path.Combine(keep, Path.GetFileName(Path.ChangeExtension(pdfPath, "html"))), overwrite: true);
        }

        var directory = Path.GetDirectoryName(pdfPath)!;
        var start = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[]
                 {
                     "run", "--rm", "--network", "none", "-v", $"{directory}:/data:ro", Image,
                     "--flavour", "ua1", "--format", "text", "-v", $"/data/{Path.GetFileName(pdfPath)}",
                 })
        {
            start.ArgumentList.Add(argument);
        }

        Process process;
        try
        {
            process = Process.Start(start)!;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }

        using (process)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            var text = (await stdout).Trim();
            return new Result(process.ExitCode == 0 && text.StartsWith("PASS", StringComparison.Ordinal), text + "\n" + (await stderr).Trim());
        }
    }
}
