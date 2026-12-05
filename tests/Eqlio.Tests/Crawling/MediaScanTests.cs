using Eqlio.Core.Media;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Audiovisual;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Video, audio and embedded players found on a page in a real browser, and what becomes of them.</summary>
[Collection(CrawlCollection.Name)]
public sealed class MediaScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_scan_lists_the_media_and_fails_only_what_the_page_shows_for_certain()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/media"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        Assert.Equal(ScanPageStatus.Completed, page.Status);
        var findings = await db.ScanIssues.AsNoTracking().Where(i => i.PageId == page.Id).ToListAsync();
        foreach (var finding in findings)
        {
            output.WriteLine($"{finding.RuleId} {finding.Kind} {finding.Selector}");
        }

        // Captions: the video without a track fails, the muted one is for review, the captioned one has no finding.
        ScanIssueKind? KindOf(string rule, string id) =>
            findings.SingleOrDefault(f => f.RuleId == rule && f.Selector == "#" + id)?.Kind;
        Assert.Equal(ScanIssueKind.Violation, KindOf(MediaReader.EngineCaptionRule, "plain"));
        Assert.Equal(ScanIssueKind.NeedsReview, KindOf(MediaReader.EngineCaptionRule, "background"));
        Assert.Null(KindOf(MediaReader.EngineCaptionRule, "captioned"));

        // Sound that plays by itself: without controls or a button it fails; a button next to it may stop it.
        Assert.Equal(ScanIssueKind.Violation, KindOf(MediaReader.EngineAudioRule, "sound"));
        Assert.Equal(ScanIssueKind.NeedsReview, KindOf(MediaReader.EngineAudioRule, "sound-button"));

        // The list: every medium in page order, the plain frame left out.
        var media = (await db.ScanPageInventories.AsNoTracking().SingleAsync(i => i.PageId == page.Id)).Data.Media;
        Assert.Equal(
            ["#captioned", "#plain", "#background", "#sound", "#sound-button", "#youtube", "#player"],
            media.Select(m => m.Selector).ToList());
        var byId = media.ToDictionary(m => m.Selector[1..]);

        Assert.True(byId["captioned"].Captions);
        Assert.False(byId["plain"].Captions);
        Assert.Equal("Read the transcript", byId["plain"].Transcript);
        Assert.Null(byId["captioned"].Transcript);
        Assert.True(byId["background"] is { Muted: true, Autoplay: true, Loop: true, Controls: false });
        Assert.False(byId["sound"].PauseNearby);
        Assert.True(byId["sound-button"].PauseNearby);
        Assert.Equal(("embed", "youtube", "Launch film"), (byId["youtube"].Kind, byId["youtube"].Provider, byId["youtube"].Name));
        Assert.Equal(("embed", "other"), (byId["player"].Kind, byId["player"].Provider));

        MediaVerdict VerdictOf(string id) => MediaJudgement.Verdict(MediaJudgement.Judge(byId[id]));
        Assert.Equal(MediaVerdict.Failure, VerdictOf("plain"));
        Assert.Equal(MediaVerdict.Failure, VerdictOf("sound"));
        // A captioned video without a description track is still for review; so is everything else here.
        Assert.Equal(MediaVerdict.Review, VerdictOf("captioned"));
        Assert.Equal(MediaVerdict.Review, VerdictOf("background"));
        Assert.Equal(MediaVerdict.Review, VerdictOf("sound-button"));
        Assert.Equal(MediaVerdict.Review, VerdictOf("youtube"));
        Assert.Equal(MediaVerdict.Review, VerdictOf("player"));
        Assert.Contains(MediaJudgement.Judge(byId["background"]), f => f.Code == MediaFindingCode.Pause);
    }

    [Fact]
    public async Task The_scan_asks_players_and_caption_files_nothing_the_page_itself_does_not_load()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/media"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        foreach (var request in Site.Requests)
        {
            output.WriteLine(request);
        }

        // The player's frame is loaded by the page, once per load of the page; nothing else is asked of it.
        var pageLoads = Site.Requests.Count(r => r == "/media");
        var player = Site.Requests.Where(r => r.StartsWith("/player/", StringComparison.Ordinal)).ToList();
        Assert.All(player, r => Assert.Equal("/player/embed/clip", r));
        Assert.InRange(player.Count, 1, pageLoads);

        // Caption tracks are read from the page's markup, not downloaded.
        Assert.False(Site.WasRequested("/media/captions.vtt"));
    }
}
