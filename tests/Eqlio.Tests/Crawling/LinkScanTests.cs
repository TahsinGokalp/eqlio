using Eqlio.Core.Links;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Crawling;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The broken-link check of a site scan: links on the scanned pages, each address asked once.</summary>
[Collection(CrawlCollection.Name)]
public sealed class LinkScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    private async Task<(Scan Scan, Dictionary<string, ScanLink> Links, Dictionary<long, string> Pages)> ScanLinksAsync(
        OtherSite other, Action<Eqlio.Core.Projects.ScanSettings>? configure = null)
    {
        Site.OtherOrigin = other.Origin;
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/links"), settings =>
        {
            settings.UseSitemap = false;
            settings.CheckLinks = true;
            settings.IncludePatterns = ["/links", "/links/more"];
            configure?.Invoke(settings);
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        var done = await db.Scans.AsNoTracking().FirstAsync(s => s.Id == scan.Id);
        var pages = await db.ScanPages.AsNoTracking().Where(p => p.ScanId == scan.Id).ToDictionaryAsync(p => p.Id, p => p.Url);
        var links = await db.ScanLinks.AsNoTracking()
            .Include(l => l.Occurrences)
            .Where(l => l.ScanId == scan.Id)
            .ToDictionaryAsync(l => l.Url.Replace(Site.Origin, string.Empty, StringComparison.Ordinal).Replace(other.Origin, "other:", StringComparison.Ordinal));
        return (done, links, pages);
    }

    [Fact]
    public async Task A_site_scan_finds_missing_pages_timeouts_missing_places_and_redirect_problems()
    {
        await using var other = await OtherSite.StartAsync();
        var (scan, links, pages) = await ScanLinksAsync(other);

        Assert.Equal(ScanStatus.Completed, scan.Status);
        output.WriteLine(string.Join("\n", links.Select(l => $"{l.Key}: {l.Value.Status} {l.Value.Problem} {l.Value.HttpStatus}")));

        // Only http and https links are listed; mail and script links are not.
        Assert.DoesNotContain(links.Keys, url => url.StartsWith("mailto", StringComparison.Ordinal) || url.StartsWith("javascript", StringComparison.Ordinal));
        Assert.All(links.Values, link => Assert.NotEqual(LinkStatus.Pending, link.Status));

        void Expect(string url, LinkStatus status, LinkProblem? problem = null, int? httpStatus = null)
        {
            Assert.True(links.ContainsKey(url), $"{url} is not listed");
            Assert.Equal(status, links[url].Status);
            Assert.Equal(problem, links[url].Problem);
            if (httpStatus is not null)
            {
                Assert.Equal(httpStatus, links[url].HttpStatus);
            }
        }

        Expect("/links/ok", LinkStatus.Ok, httpStatus: 200);
        Expect("/links/gone", LinkStatus.Broken, LinkProblem.HttpError, 404);
        Expect("/links/slow", LinkStatus.Broken, LinkProblem.Timeout);
        Expect("/links/target#section-2", LinkStatus.Ok);
        Expect("/links/target#nowhere", LinkStatus.Broken, LinkProblem.MissingAnchor, 200);
        Expect("/links#main", LinkStatus.Ok);
        Expect("/links#search", LinkStatus.Broken, LinkProblem.MissingAnchor);
        Expect("/links/hop-1", LinkStatus.Warning, LinkProblem.RedirectChain, 200);
        Assert.Equal(2, links["/links/hop-1"].Redirects);
        Assert.Equal(Site.Url("/links/ok"), links["/links/hop-1"].FinalUrl);
        Expect("/links/loop", LinkStatus.Broken, LinkProblem.TooManyRedirects);
        Expect("/links/head-refused", LinkStatus.Ok, httpStatus: 200);
        Expect("/private/secret", LinkStatus.Skipped, LinkProblem.Robots);
        Assert.False(Site.WasRequested("/private/secret"));
        Expect("other:/ok", LinkStatus.Ok, httpStatus: 200);
        Expect("other:/ok#part", LinkStatus.Ok);
        Expect("other:/busy", LinkStatus.Unverified, LinkProblem.BotBlocked, 429);
        Expect("other:/bots", LinkStatus.Unverified, LinkProblem.BotBlocked, 403);
        Expect("other:/missing", LinkStatus.Broken, LinkProblem.HttpError, 404);
        Expect("http://no-such-host.invalid/", LinkStatus.Broken, LinkProblem.DnsError);
        Assert.True(links["other:/ok"].External);
        Assert.False(links["/links/ok"].External);

        // A skip link is marked on its page; a link found on two pages lists both, with its text there.
        Assert.True(links["/links#search"].Occurrences.Single().SkipLink);
        Assert.Equal("Skip to the search", links["/links#search"].Occurrences.Single().Text);
        Assert.False(links["/links/ok"].Occurrences.Single().SkipLink);
        Assert.Equal(
            [Site.Url("/links"), Site.Url("/links/more")],
            links["/links/gone"].Occurrences.Select(o => pages[o.PageId]).Order(StringComparer.Ordinal));

        // A page the scan checked is not asked again.
        Assert.Single(Site.Requests, path => path == "/links/more");
    }

    [Fact]
    public async Task An_address_on_another_site_is_asked_once_per_scan_and_a_rate_limit_is_not_asked_again()
    {
        await using var other = await OtherSite.StartAsync();
        await ScanLinksAsync(other);

        // Linked three times from two pages, once with a fragment: one request. HEAD answered, so no GET.
        Assert.Equal(1, other.RequestsTo("/ok"));
        // 429 is not asked again with GET.
        Assert.Equal(1, other.RequestsTo("/busy"));
    }

    [Fact]
    public async Task Links_to_other_sites_are_not_asked_when_the_project_turns_them_off()
    {
        await using var other = await OtherSite.StartAsync();
        var (_, links, _) = await ScanLinksAsync(other, settings => settings.CheckExternalLinks = false);

        Assert.Equal(LinkStatus.Skipped, links["other:/ok"].Status);
        Assert.Equal(LinkProblem.ExternalOff, links["other:/ok"].Problem);
        Assert.Equal(LinkProblem.ExternalOff, links["http://no-such-host.invalid/"].Problem);
        Assert.Equal(0, other.RequestsTo("/ok"));
        Assert.Equal(LinkStatus.Broken, links["/links/gone"].Status);
    }

    [Fact]
    public async Task No_links_are_listed_when_the_project_turns_the_check_off()
    {
        await using var other = await OtherSite.StartAsync();
        var (_, links, _) = await ScanLinksAsync(other, settings => settings.CheckLinks = false);

        Assert.Empty(links);
        Assert.Empty(other.Requests);
        Assert.False(Site.WasRequested("/links/ok"));
    }

    [Fact]
    public void Anchors_are_read_from_ids_and_anchor_names()
    {
        var anchors = SiteFetcher.AnchorsIn("""
            <h2 id="one">One</h2><div class="x" id='two'></div><a name="three"></a><p data-id="no">x</p><span id=four>4</span>
            <h3 id="caf&eacute;">Café</h3>
            """);

        Assert.Equal(["café", "four", "one", "three", "two"], anchors.Order(StringComparer.Ordinal));
        Assert.True(ScanLink.AnchorExists("Top", anchors));
        Assert.Equal("café", ScanLink.FragmentOf("https://example.com/a#caf%C3%A9"));
        Assert.Null(ScanLink.FragmentOf("https://example.com/a#"));
    }
}
