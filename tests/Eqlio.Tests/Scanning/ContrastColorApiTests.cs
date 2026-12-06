using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Deque.AxeCore.Commons;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;

namespace Eqlio.Tests.Scanning;

/// <summary>The colours of a project's contrast failures, for the palette tool.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ContrastColorApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task The_latest_finished_scan_gives_its_contrast_colour_pairs_most_frequent_first()
    {
        var projectId = await CreateProjectAsync();
        var empty = await GetAsync($"/api/projects/{projectId}/contrast-colors");
        Assert.Null(empty["scanId"]);
        Assert.Empty(empty["pairs"]!.AsArray());

        await StoreScanAsync(projectId, DateTimeOffset.UtcNow.AddDays(-1), ("#111111", "#222222"));
        var latest = await StoreScanAsync(projectId, DateTimeOffset.UtcNow,
            ("#777777", "#ffffff"), ("#777777", "#ffffff"), ("#aaaaaa", "#eeeeee"), (null, null));

        var list = await GetAsync($"/api/projects/{projectId}/contrast-colors");
        Assert.Equal(latest, list["scanId"]!.GetValue<Guid>());
        var pairs = list["pairs"]!.AsArray();
        Assert.Equal(
            [("#777777", "#ffffff", 2), ("#aaaaaa", "#eeeeee", 1)],
            pairs.Select(p => (p!["foreground"]!.GetValue<string>(), p["background"]!.GetValue<string>(), p["occurrences"]!.GetValue<int>())));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/contrast-colors")).StatusCode);
    }

    [Fact]
    public void The_measured_colours_are_read_from_the_engines_check_data()
    {
        var node = new AxeResultNode
        {
            Any =
            [
                new AxeResultCheck
                {
                    Id = "color-contrast",
                    Data = JObject.Parse("""{"fgColor":"#777777","bgColor":"#FFF","contrastRatio":4.47}"""),
                },
            ],
        };
        Assert.Equal(("#777777", "#ffffff"), ContrastColors.Read(node));

        var unknown = new AxeResultNode
        {
            Any = [new AxeResultCheck { Id = "color-contrast", Data = JObject.Parse("""{"fgColor":"#777777","bgColor":null}""") }],
        };
        Assert.Equal((null, null), ContrastColors.Read(unknown));
        Assert.Null(ContrastColors.Normalize("rgb(0, 0, 0)"));
    }

    private async Task<Guid> CreateProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Colours {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
    }

    private async Task<Guid> StoreScanAsync(Guid projectId, DateTimeOffset createdAt, params (string? Foreground, string? Background)[] colours)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var scan = new Scan { ProjectId = projectId, Url = "https://example.com/", Status = ScanStatus.Completed, CreatedAt = createdAt };
        db.Scans.Add(scan);
        await db.SaveChangesAsync();
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Sequence = 0, Status = ScanPageStatus.Completed };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();
        var index = 0;
        foreach (var (foreground, background) in colours)
        {
            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scan.Id,
                PageId = page.Id,
                RuleId = "color-contrast",
                Impact = "serious",
                Help = "Contrast",
                Selector = $"p:nth-child({++index})",
                ForegroundColor = foreground,
                BackgroundColor = background,
            });
        }

        db.ScanIssues.Add(new ScanIssue { ScanId = scan.Id, PageId = page.Id, RuleId = "image-alt", Impact = "critical", Help = "Alt", ForegroundColor = "#000000", BackgroundColor = "#000000" });
        await db.SaveChangesAsync();
        return scan.Id;
    }

    private async Task<JsonObject> GetAsync(string path)
    {
        var response = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }
}
