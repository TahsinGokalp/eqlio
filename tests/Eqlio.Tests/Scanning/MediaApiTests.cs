using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Scanning;

/// <summary>The media of a scan through the API: grouped across pages, judged and filtered by kind.</summary>
[Collection(PostgresCollection.Name)]
public sealed class MediaApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Media_are_listed_once_with_their_pages_failures_first()
    {
        var scanId = await StoreScanAsync();

        var list = await GetAsync($"/api/scans/{scanId}/media");
        Assert.Equal(2, list["counts"]!["video"]!.GetValue<int>());
        Assert.Equal(1, list["counts"]!["embed"]!.GetValue<int>());
        Assert.Equal(0, list["counts"]!["audio"]!.GetValue<int>());
        Assert.Equal(1, list["failures"]!.GetValue<int>());
        Assert.False(list["truncated"]!.GetValue<bool>());

        var media = list["media"]!.AsArray();
        Assert.Equal(
            ["https://example.com/plain.mp4", "https://example.com/captioned.mp4", "https://www.youtube.com/embed/abc"],
            media.Select(m => m!["source"]!.GetValue<string>()));

        var plain = media[0]!;
        Assert.Equal("failure", plain["verdict"]!.GetValue<string>());
        var captions = plain["findings"]!.AsArray().Single(f => f!["code"]!.GetValue<string>() == "captions")!;
        Assert.True(captions["failure"]!.GetValue<bool>());
        Assert.Equal(["1.2.2"], captions["criteria"]!.AsArray().Select(c => c!.GetValue<string>()));
        Assert.Equal("Transcript", plain["transcript"]!.GetValue<string>());

        // The player in the footer of both pages is one item with two pages; it is for review, never a failure.
        var player = media[2]!;
        Assert.Equal(("embed", "youtube", "review"),
            (player["kind"]!.GetValue<string>(), player["provider"]!.GetValue<string>(), player["verdict"]!.GetValue<string>()));
        Assert.Equal(["https://example.com/", "https://example.com/about"],
            player["pages"]!.AsArray().Select(p => p!["pageUrl"]!.GetValue<string>()));

        var embeds = (await GetAsync($"/api/scans/{scanId}/media?kind=embed"))["media"]!.AsArray();
        Assert.Single(embeds);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/media?kind=gif")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/media")).StatusCode);

        var detail = await GetAsync($"/api/scans/{scanId}");
        Assert.Equal(4, detail["mediaCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_scan_without_media_lists_none()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Empty {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        var list = await GetAsync($"/api/scans/{scanId}/media");
        Assert.Empty(list["media"]!.AsArray());
        Assert.Equal(0, (await GetAsync($"/api/scans/{scanId}"))["mediaCount"]!.GetValue<int>());
    }

    private async Task<JsonObject> GetAsync(string path)
    {
        var response = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    private async Task<Guid> StoreScanAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var home = new ScanPage { ScanId = scanId, Url = "https://example.com/", Title = "Home", Sequence = 0, Status = ScanPageStatus.Completed };
        var about = new ScanPage { ScanId = scanId, Url = "https://example.com/about", Title = "About", Sequence = 1, Status = ScanPageStatus.Completed };
        db.ScanPages.AddRange(home, about);
        await db.SaveChangesAsync();

        var player = new InventoryMedia("footer > iframe", "embed", "https://www.youtube.com/embed/abc", false, false, false, true, Provider: "youtube");
        db.ScanPageInventories.AddRange(
            new ScanPageInventory
            {
                PageId = home.Id,
                Data = new PageInventory
                {
                    Media =
                    [
                        new InventoryMedia("#captioned", "video", "https://example.com/captioned.mp4", true, false, false, true),
                        player,
                    ],
                },
            },
            new ScanPageInventory
            {
                PageId = about.Id,
                Data = new PageInventory
                {
                    Media =
                    [
                        new InventoryMedia("#plain", "video", "https://example.com/plain.mp4", false, false, false, true, Transcript: "Transcript"),
                        player,
                    ],
                },
            });
        await db.SaveChangesAsync();
        return scanId;
    }
}
