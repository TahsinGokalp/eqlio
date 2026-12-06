using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Data;
using Eqlio.Core.Links;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Scanning;

/// <summary>The links of a scan through the API: the list, its filters, the skip-link criterion and the CSV export.</summary>
[Collection(PostgresCollection.Name)]
public sealed class LinkApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Links_are_listed_broken_first_with_their_pages_and_filtered()
    {
        var scanId = await StoreScanAsync();

        var list = await GetAsync($"/api/scans/{scanId}/links");
        Assert.Equal(2, list["counts"]!["broken"]!.GetValue<int>());
        Assert.Equal(1, list["counts"]!["unverified"]!.GetValue<int>());
        Assert.Equal(1, list["counts"]!["ok"]!.GetValue<int>());
        Assert.False(list["pending"]!.GetValue<bool>());
        Assert.Equal(4, list["total"]!.GetValue<int>());

        var links = list["links"]!.AsArray();
        Assert.Equal(
            ["https://example.com/#content", "https://example.com/old", "https://other.example/busy", "https://example.com/about"],
            links.Select(l => l!["url"]!.GetValue<string>()));

        // A broken skip link names the criterion; other broken links do not.
        Assert.Equal("2.4.1", links[0]!["criterion"]!.GetValue<string>());
        Assert.Equal("missingAnchor", links[0]!["problem"]!.GetValue<string>());
        Assert.True(links[0]!["occurrences"]![0]!["skipLink"]!.GetValue<bool>());
        Assert.Null(links[1]!["criterion"]);
        Assert.Equal(404, links[1]!["httpStatus"]!.GetValue<int>());
        Assert.Equal(["https://example.com/", "https://example.com/about"], links[1]!["occurrences"]!.AsArray().Select(o => o!["pageUrl"]!.GetValue<string>()));
        Assert.Equal("Old page", links[1]!["occurrences"]![0]!["text"]!.GetValue<string>());
        Assert.True(links[2]!["external"]!.GetValue<bool>());
        Assert.Equal("unverified", links[2]!["status"]!.GetValue<string>());

        var broken = (await GetAsync($"/api/scans/{scanId}/links?status=broken"))["links"]!.AsArray();
        Assert.Equal(2, broken.Count);
        var external = (await GetAsync($"/api/scans/{scanId}/links?scope=external"))["links"]!.AsArray();
        Assert.Equal("https://other.example/busy", Assert.Single(external)!["url"]!.GetValue<string>());

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/links?status=gone")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/links?status=1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/links?scope=all")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/links")).StatusCode);

        var detail = await GetAsync($"/api/scans/{scanId}");
        Assert.Equal(4, detail["linkCount"]!.GetValue<int>());
        Assert.Equal(2, detail["brokenLinkCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task The_export_has_a_row_for_each_link_and_page()
    {
        var scanId = await StoreScanAsync();

        var export = await admin.Http.GetAsync($"/api/scans/{scanId}/links/export?lang=en&status=broken");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var bytes = await export.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("link,external,status,problem,http_status,redirects,final_url,criterion,page,link_text,skip_link", lines[0]);
        Assert.Equal(
            [
                "https://example.com/#content,no,broken,missingAnchor,200,0,,2.4.1,https://example.com/,Skip to content,yes",
                "https://example.com/old,no,broken,httpError,404,0,,,https://example.com/,Old page,no",
                "https://example.com/old,no,broken,httpError,404,0,,,https://example.com/about,'=Old,no",
            ],
            lines[1..]);

        var turkish = Encoding.UTF8.GetString(await (await admin.Http.GetAsync($"/api/scans/{scanId}/links/export?lang=tr&scope=external")).Content.ReadAsByteArrayAsync());
        Assert.Contains("https://other.example/busy;yes;unverified;botBlocked;429;0;;;https://example.com/;Busy;no", turkish);
    }

    [Fact]
    public async Task New_projects_check_links_unless_told_not_to()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Links {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var project = (await created.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.True(project["settings"]!["checkLinks"]!.GetValue<bool>());
        Assert.True(project["settings"]!["checkExternalLinks"]!.GetValue<bool>());

        var off = await admin.PostAsync("/api/projects", new
        {
            name = $"Links {Guid.NewGuid():N}", baseUrl = "https://example.com/", settings = new { checkExternalLinks = false },
        });
        Assert.False((await off.Content.ReadFromJsonAsync<JsonObject>())!["settings"]!["checkExternalLinks"]!.GetValue<bool>());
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

        var now = DateTimeOffset.UtcNow;
        db.ScanLinks.AddRange(
            new ScanLink
            {
                ScanId = scanId, Url = "https://example.com/old", Status = LinkStatus.Broken, Problem = LinkProblem.HttpError, HttpStatus = 404,
                FoundAt = now, CheckedAt = now,
                Occurrences = [new ScanLinkOccurrence { PageId = about.Id, Text = "=Old" }, new ScanLinkOccurrence { PageId = home.Id, Text = "Old page" }],
            },
            new ScanLink
            {
                ScanId = scanId, Url = "https://example.com/#content", Status = LinkStatus.Broken, Problem = LinkProblem.MissingAnchor,
                HttpStatus = 200, FoundAt = now, CheckedAt = now,
                Occurrences = [new ScanLinkOccurrence { PageId = home.Id, Text = "Skip to content", SkipLink = true }],
            },
            new ScanLink
            {
                ScanId = scanId, Url = "https://other.example/busy", External = true, Status = LinkStatus.Unverified,
                Problem = LinkProblem.BotBlocked, HttpStatus = 429, FoundAt = now, CheckedAt = now,
                Occurrences = [new ScanLinkOccurrence { PageId = home.Id, Text = "Busy" }],
            },
            new ScanLink
            {
                ScanId = scanId, Url = "https://example.com/about", Status = LinkStatus.Ok, HttpStatus = 200, FoundAt = now, CheckedAt = now,
                Occurrences = [new ScanLinkOccurrence { PageId = home.Id, Text = "About" }],
            });
        await db.SaveChangesAsync();
        return scanId;
    }
}
