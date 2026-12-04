using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>What a scan reads of a page for the guided tests, with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class InventoryScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_scanned_page_keeps_its_images_headings_fields_media_landmarks_and_skip_links()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url("/contents"),
            settings => settings.Viewports = [ProjectRules.Desktop, ProjectRules.Mobile],
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        Assert.Equal(ScanPageStatus.Completed, page.Status);
        var inventory = (await db.ScanPageInventories.AsNoTracking().SingleAsync(i => i.PageId == page.Id)).Data;

        Assert.Equal("tr", inventory.Language);
        Assert.Equal("Contents", inventory.Title);

        // Rendered images only; the hidden one is left out.
        Assert.Equal(5, inventory.Images.Count);
        var logo = Assert.Single(inventory.Images, i => i.Alt == "Home");
        Assert.True(logo.InLink);
        Assert.Contains("/logo.png", logo.Source);
        var red = Assert.Single(inventory.Images, i => i.Alt == "A red pixel");
        Assert.False(red.Hidden);
        Assert.False(red.InLink);
        Assert.True(Assert.Single(inventory.Images, i => i.Alt == string.Empty).Hidden);
        var missing = Assert.Single(inventory.Images, i => i.Selector == "#no-alt");
        Assert.Null(missing.Alt);
        Assert.Null(missing.Name);
        var chart = Assert.Single(inventory.Images, i => i.Kind == "svg");
        Assert.Equal("A chart", chart.Name);

        Assert.Equal(
            [(1, "Contents"), (2, "Form"), (3, "Media")],
            inventory.Headings.Select(h => (h.Level, h.Text)).ToList());

        Assert.Equal(4, inventory.Fields.Count);
        var name = inventory.Fields[0];
        Assert.Equal(("input:text", "Your name", "label", true, "name"), (name.Type, name.Label, name.LabelSource, name.Required, name.Autocomplete));
        Assert.Equal(("input:email", "E-mail", "aria-label"), (inventory.Fields[1].Type, inventory.Fields[1].Label, inventory.Fields[1].LabelSource));
        Assert.Equal(("Search", "placeholder"), (inventory.Fields[2].Label, inventory.Fields[2].LabelSource));
        Assert.Equal(("select", null, "none"), (inventory.Fields[3].Type, inventory.Fields[3].Label, inventory.Fields[3].LabelSource));

        Assert.Equal(["video", "audio", "embed"], inventory.Media.Select(m => m.Kind).ToList());
        Assert.True(inventory.Media[0].Captions);
        Assert.True(inventory.Media[0].Controls);
        Assert.True(inventory.Media[1].Autoplay);
        Assert.False(inventory.Media[1].Captions);
        Assert.True(inventory.Media[2].Autoplay);

        Assert.Equal(["banner", "navigation", "main", "contentinfo"], inventory.Landmarks.Select(l => l.Role).ToList());
        Assert.Equal("Main", inventory.Landmarks[1].Name);

        var skip = Assert.Single(inventory.SkipLinks);
        Assert.Equal(("Skip to content", "main", true), (skip.Text, skip.Target, skip.TargetExists));
    }
}
