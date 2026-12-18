using Eqlio.Core.Ai.Review;
using Eqlio.Core.Scans;
using Eqlio.Scanner.AiReview;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Reading a scanned page for an AI review, with a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class AiReviewReadTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_page_is_read_with_its_links_images_headings_labels_and_text()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/ai-review"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        db.ChangeTracker.Clear();

        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        var inventory = (await db.ScanPageInventories.AsNoTracking().SingleAsync(i => i.PageId == page.Id)).Data;
        var kinds = Enum.GetValues<AiReviewKind>();
        Assert.All(kinds, kind => Assert.True(AiReviewItems.Planned(kind, inventory)));

        var now = DateTimeOffset.UtcNow;
        var run = new AiReviewRun
        {
            Id = Guid.CreateVersion7(),
            ScanId = scan.Id,
            Kinds = [.. kinds],
            Status = AiReviewRunStatus.Reading,
            CreatedAt = now,
            UpdatedAt = now,
            Pages = [new AiReviewPage { PageId = page.Id, Kinds = [.. kinds], Status = AiReviewPageStatus.Queued, UpdatedAt = now }],
        };
        db.AiReviewRuns.Add(run);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var queue = new RecordingQueue();
        var reader = new AiReviewReader(db, fixture.Scanner, fixture.Evidence, queue, TimeProvider.System, new TestOutputLogger<AiReviewReader>(output));
        await reader.ReadAsync(run.Id, CancellationToken.None);
        db.ChangeTracker.Clear();

        Assert.Equal([run.Id], queue.Reviewed);
        Assert.Equal(AiReviewRunStatus.Reviewing, (await db.AiReviewRuns.AsNoTracking().SingleAsync()).Status);
        var stored = await db.AiReviewPages.AsNoTracking().SingleAsync();
        Assert.Equal(AiReviewPageStatus.Read, stored.Status);
        var content = stored.Content!;
        Assert.Equal("Opening hours", content.Title);
        Assert.Equal("en-GB", content.Language);

        // Links and buttons with a name; the link without one is the rule engine's.
        var more = content.Controls.Single(c => c.Selector == "#more1");
        Assert.Equal(("link", "Read more"), (more.Kind, more.Name));
        Assert.EndsWith("/hours", more.Target, StringComparison.Ordinal);
        Assert.Contains("Opening hours change in winter.", more.Context, StringComparison.Ordinal);
        Assert.DoesNotContain(content.Controls, c => c.Selector == "#empty");
        Assert.Contains(content.Controls, c => c.Kind == "button" && c.Name == "Send");
        var items = AiReviewItems.For(AiReviewKind.Links, content);
        Assert.Contains(AiReviewItems.SameTextDifferentTargets(content, items), group => group.Count == 2);

        // Only the image with an alternative to judge is taken; the one without alt and the decorative one are not.
        var image = Assert.Single(content.Images);
        Assert.Equal(("#team", "Logo", "Our team"), (image.Selector, image.Alt, image.Caption));
        Assert.Equal([0xFF, 0xD8], (await File.ReadAllBytesAsync(fixture.Evidence.Resolve(image.ImagePath)!))[..2]);

        var welcome = content.Headings.Single(h => h.Text == "Welcome");
        Assert.Contains("Opening hours change in winter.", welcome.Following, StringComparison.Ordinal);
        Assert.DoesNotContain("Pursuant", welcome.Following, StringComparison.Ordinal);
        Assert.Contains(content.Headings, h => h is { Level: 2, Text: "Section 1" });

        var field = Assert.Single(content.Fields);
        Assert.Equal(("#f1", "Field 1"), (field.Selector, field.Label));

        // The text is the main content's paragraphs, without the navigation.
        Assert.Contains(content.Text, t => t.StartsWith("Pursuant", StringComparison.Ordinal));
        Assert.DoesNotContain(content.Text, t => t == "Home");
        Assert.Single(AiReviewItems.For(AiReviewKind.PlainLanguage, content));
    }

    private sealed class RecordingQueue : IAiReviewQueue
    {
        public List<Guid> Reviewed { get; } = [];

        public void Read(Guid runId)
        {
        }

        public void Review(Guid runId) => Reviewed.Add(runId);
    }
}
