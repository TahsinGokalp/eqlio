using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Scanner.AltText;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Taking images and their surroundings from a scanned page for alternative-text suggestions, with a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class AltTextCaptureTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task Each_image_is_taken_alone_with_its_caption_link_heading_and_language()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/alt-images"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        db.ChangeTracker.Clear();

        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        var inventory = (await db.ScanPageInventories.AsNoTracking().SingleAsync(i => i.PageId == page.Id)).Data;
        var candidates = inventory.Images.Where(i => AltTextCandidates.Assess(i) is not null).ToList();
        Assert.Equal(5, candidates.Count);

        var now = DateTimeOffset.UtcNow;
        var suggestions = candidates.Select(image => new AltTextSuggestion
        {
            Id = Guid.CreateVersion7(),
            ScanId = scan.Id,
            PageId = page.Id,
            Selector = image.Selector,
            Kind = image.Kind,
            Reason = AltTextCandidates.Assess(image)!.Value,
            Status = AltTextStatus.Queued,
            Language = "de",
            CreatedAt = now,
            UpdatedAt = now,
        }).ToList();
        // One that is no longer on the page.
        suggestions.Add(new AltTextSuggestion
        {
            Id = Guid.CreateVersion7(), ScanId = scan.Id, PageId = page.Id, Selector = "#gone", Kind = "img",
            Status = AltTextStatus.Queued, CreatedAt = now, UpdatedAt = now,
        });
        db.AltTextSuggestions.AddRange(suggestions);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var queue = new RecordingQueue();
        var capturer = new AltTextCapturer(
            db, fixture.Scanner, fixture.Evidence, queue, TimeProvider.System, new TestOutputLogger<AltTextCapturer>(output));
        await capturer.CaptureAsync([.. suggestions.Select(s => s.Id)], CancellationToken.None);
        db.ChangeTracker.Clear();

        var stored = await db.AltTextSuggestions.AsNoTracking().ToDictionaryAsync(s => s.Selector);
        AltTextSuggestion BySelector(string id) => stored.Values.Single(s => s.Selector.Contains(id, StringComparison.Ordinal));

        var chart = BySelector("chart");
        Assert.Equal(AltTextStatus.Suggesting, chart.Status);
        Assert.Equal("Sales by month", chart.Context!.Caption);
        Assert.Equal("Products", chart.Context.Heading);
        Assert.Equal("Alt images", chart.Context.PageTitle);
        Assert.Equal((200, 100), (chart.Context.Width, chart.Context.Height));
        var file = fixture.Evidence.Resolve(chart.ImagePath)!;
        var bytes = await File.ReadAllBytesAsync(file);
        Assert.Equal([0xFF, 0xD8], bytes[..2]);

        var logo = BySelector("logo");
        Assert.Equal("link", logo.Context!.Control);
        Assert.EndsWith("/b", logo.Context.LinkTarget, StringComparison.Ordinal);
        Assert.Equal("Back to the shop", logo.Context.ControlText);

        var photo = BySelector("photo");
        Assert.Equal("IMG_2041.jpg", photo.Context!.Alt);
        Assert.Contains("bicycle is red", photo.Context.NearbyText, StringComparison.Ordinal);
        Assert.Equal("de", photo.Language);

        // The nearest lang decides the language of the alternative.
        var team = BySelector("team");
        Assert.Equal("fr", team.Language);
        Assert.Contains("Lyon", team.Context!.NearbyText, StringComparison.Ordinal);

        Assert.Equal(("failed", "tooSmall"), (BySelector("tiny").Status.ToString().ToLowerInvariant(), BySelector("tiny").Error));
        Assert.Equal(("failed", "notFound"), (BySelector("#gone").Status.ToString().ToLowerInvariant(), BySelector("#gone").Error));

        var handed = Assert.Single(queue.Suggested);
        Assert.Equal(4, handed.Count);
        Assert.Empty(queue.Captured);
    }

    private sealed class RecordingQueue : IAltTextQueue
    {
        public List<IReadOnlyList<Guid>> Captured { get; } = [];

        public List<IReadOnlyList<Guid>> Suggested { get; } = [];

        public void Capture(IReadOnlyList<Guid> suggestionIds) => Captured.Add(suggestionIds);

        public void Suggest(IReadOnlyList<Guid> suggestionIds) => Suggested.Add(suggestionIds);
    }
}
