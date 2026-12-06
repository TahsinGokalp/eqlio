using Eqlio.Core.Documents;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Crawling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Documents linked from the pages of a site scan: found, listed with their pages and looked at lightly.</summary>
[Collection(CrawlCollection.Name)]
public sealed class DocumentScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_site_scan_lists_linked_documents_with_the_pages_that_link_to_them()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/documents"), settings =>
        {
            settings.UseSitemap = false;
            settings.MaxDepth = 1;
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        Assert.Equal(ScanStatus.Completed, (await db.Scans.AsNoTracking().FirstAsync(s => s.Id == scan.Id)).Status);
        var pages = await db.ScanPages.AsNoTracking().Where(p => p.ScanId == scan.Id).ToDictionaryAsync(p => p.Id, p => p.Url);
        var documents = await db.ScanDocuments.AsNoTracking()
            .Include(d => d.Links)
            .Where(d => d.ScanId == scan.Id)
            .ToDictionaryAsync(d => d.Url.StartsWith(Site.Origin, StringComparison.Ordinal) ? d.Url[Site.Origin.Length..] : d.Url);

        Assert.Equal(
            ["/docs/annual-report.pdf", "/docs/budget.xlsx", "/docs/large.pdf", "/docs/letter.docx", "/docs/missing.pdf",
             "/docs/price-list.pdf", "/docs/slides.pptx", "/private/hidden.pdf", "https://example.org/manual.pdf"],
            documents.Keys.Order(StringComparer.Ordinal));

        // The four types, each with the pages that link to it.
        Assert.Equal(DocumentType.Pdf, documents["/docs/annual-report.pdf"].Type);
        Assert.Equal(DocumentType.Word, documents["/docs/letter.docx"].Type);
        Assert.Equal(DocumentType.Excel, documents["/docs/budget.xlsx"].Type);
        Assert.Equal(DocumentType.PowerPoint, documents["/docs/slides.pptx"].Type);
        Assert.Equal(
            [Site.Url("/documents"), Site.Url("/documents/more")],
            documents["/docs/annual-report.pdf"].Links.Select(l => pages[l.PageId]).Order(StringComparer.Ordinal));
        Assert.Equal(
            [Site.Url("/documents"), Site.Url("/documents/more")],
            documents["/docs/letter.docx"].Links.Select(l => pages[l.PageId]).Order(StringComparer.Ordinal));
        Assert.Single(documents["/docs/slides.pptx"].Links);

        // The text a reader hears for each link.
        string? TextOn(string document, string page) =>
            documents[document].Links.Single(l => pages[l.PageId] == Site.Url(page)).Text;
        Assert.Equal("Annual report (PDF, 1 KB)", TextOn("/docs/annual-report.pdf", "/documents"));
        Assert.Equal("The annual report", TextOn("/docs/annual-report.pdf", "/documents/more"));
        Assert.Equal("Letter template", TextOn("/docs/letter.docx", "/documents"));
        Assert.Equal("Budget, Excel, 12 KB", TextOn("/docs/budget.xlsx", "/documents"));
        Assert.Equal("Slides", TextOn("/docs/slides.pptx", "/documents"));

        // Sizes from the headers, also when HEAD is refused.
        Assert.All(documents.Values.Where(d => d.Url.StartsWith(Site.Origin + "/docs/", StringComparison.Ordinal) && !d.Url.EndsWith("missing.pdf", StringComparison.Ordinal)),
            d => Assert.Equal(DocumentStatus.Checked, d.Status));
        Assert.Equal(2048, documents["/docs/letter.docx"].Size);
        Assert.Equal(12 * 1024, documents["/docs/budget.xlsx"].Size);
        Assert.Equal(4096, documents["/docs/slides.pptx"].Size);
        Assert.Equal(TestSite.TaggedPdf.Length, documents["/docs/annual-report.pdf"].Size);
        Assert.Equal(TestSite.LargePdfSize, documents["/docs/large.pdf"].Size);
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", documents["/docs/letter.docx"].ContentType);

        // The first look at the PDFs.
        var tagged = documents["/docs/annual-report.pdf"];
        Assert.True(tagged.Tagged);
        Assert.True(tagged.HasTitle);
        Assert.True(tagged.HasLanguage);
        Assert.Equal("en-GB", tagged.Language);
        var untagged = documents["/docs/price-list.pdf"];
        Assert.False(untagged.Tagged);
        Assert.False(untagged.HasLanguage);
        Assert.Null(untagged.HasTitle);
        var large = documents["/docs/large.pdf"];
        Assert.Null(large.Tagged);
        Assert.Null(large.HasTitle);
        Assert.Null(large.HasLanguage);
        Assert.False(Site.LargePdfSentWhole);

        // Office files are never read, only asked for their headers.
        Assert.All(new[] { "letter.docx", "slides.pptx" }, name => Assert.Null(documents["/docs/" + name].Tagged));

        Assert.Equal(DocumentStatus.Failed, documents["/docs/missing.pdf"].Status);
        Assert.Equal(DocumentProblem.HttpError, documents["/docs/missing.pdf"].Problem);
        Assert.Equal(404, documents["/docs/missing.pdf"].HttpStatus);
        Assert.Equal(DocumentStatus.Skipped, documents["https://example.org/manual.pdf"].Status);
        Assert.Equal(DocumentProblem.OffSite, documents["https://example.org/manual.pdf"].Problem);
        Assert.Equal(DocumentStatus.Skipped, documents["/private/hidden.pdf"].Status);
        Assert.Equal(DocumentProblem.Robots, documents["/private/hidden.pdf"].Problem);
        Assert.False(Site.WasRequested("/private/hidden.pdf"));

        // Documents are not pages.
        Assert.DoesNotContain(pages.Values, url => url.Contains("/docs/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_first_look_reads_no_more_than_its_limit_from_a_server_that_ignores_ranges()
    {
        var policy = fixture.Scanner.Policy;
        await using var fetcher = new SiteFetcher(policy, "Eqlio-test", NullLogger.Instance);

        var response = await fetcher.InspectDocumentAsync(new Uri(Site.Url("/docs/large.pdf")), 64 * 1024, CancellationToken.None);

        Assert.Equal(200, response.Status);
        Assert.Equal(64 * 1024, response.Head!.Length);
        Assert.False(response.Complete);
        Assert.Equal(TestSite.LargePdfSize, response.Size);

        // The response was closed after the bytes were read: the server never got to send the whole file.
        await Task.Delay(500);
        Assert.False(Site.LargePdfSentWhole);
        Assert.True(Site.LargePdfBytesSent < TestSite.LargePdfSize / 2, $"{Site.LargePdfBytesSent} bytes were sent");
    }

    [Fact]
    public async Task A_server_that_honours_ranges_sends_only_the_first_bytes()
    {
        await using var fetcher = new SiteFetcher(fixture.Scanner.Policy, "Eqlio-test", NullLogger.Instance);

        var response = await fetcher.InspectDocumentAsync(new Uri(Site.Url("/docs/price-list.pdf")), 1024, CancellationToken.None);

        Assert.Equal(206, response.Status);
        Assert.Equal(1024, response.Head!.Length);
        Assert.False(response.Complete);
        Assert.Equal(TestSite.UntaggedPdf.Length, response.Size);
    }

    [Fact]
    public async Task Documents_on_internal_addresses_are_refused_by_the_target_checks()
    {
        // The fixture allows only 127.0.0.1; another loopback address is internal and refused.
        await using var fetcher = new SiteFetcher(fixture.Scanner.Policy, "Eqlio-test", NullLogger.Instance);
        var port = new Uri(Site.Origin).Port;

        var response = await fetcher.InspectDocumentAsync(new Uri($"http://127.0.0.2:{port}/docs/annual-report.pdf"), 1024, CancellationToken.None);

        Assert.True(response.Blocked);
        Assert.Null(response.Head);
    }
}
