using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>The keyboard walk of a page and the project setting that switches keyboard checks on and off.</summary>
[Collection(PostgresCollection.Name)]
public sealed class KeyboardApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly byte[] Image = [.. "RIFF\0\0\0\0WEBPVP8 "u8.ToArray(), 5, 6, 7];

    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Keyboard_checks_are_on_for_new_projects_and_can_be_switched_off()
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Keyboard on", baseUrl = "https://example.com/" });
        var project = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(project.GetProperty("settings").GetProperty("keyboardChecks").GetBoolean());

        var off = await admin.PostAsync("/api/projects", new
        {
            name = "Keyboard off", baseUrl = "https://example.org/", settings = new { keyboardChecks = false },
        });
        Assert.Equal(HttpStatusCode.Created, off.StatusCode);
        var id = (await off.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var read = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{id}");
        Assert.False(read.GetProperty("settings").GetProperty("keyboardChecks").GetBoolean());
    }

    [Fact]
    public async Task A_page_walked_with_the_keyboard_has_its_stops_and_screenshot()
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Walked", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        long walkedId, otherId;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var walked = new ScanPage { ScanId = scanId, Url = "https://example.com/", Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
            var other = new ScanPage { ScanId = scanId, Url = "https://example.com/a", Status = ScanPageStatus.Completed, Viewports = ["desktop"], Sequence = 1 };
            db.ScanPages.AddRange(walked, other);
            await db.SaveChangesAsync();
            (walkedId, otherId) = (walked.Id, other.Id);

            var evidence = new EvidenceStore(app.StoragePath);
            db.ScanPageKeyboards.Add(new ScanPageKeyboard
            {
                PageId = walked.Id,
                ScreenshotPath = await evidence.WriteAsync(scanId, walked.Id, "keyboard", Image, CancellationToken.None),
                Data = new KeyboardWalk
                {
                    End = KeyboardWalkEnd.Trapped,
                    DurationMs = 812,
                    ViewportWidth = 1280,
                    ViewportHeight = 720,
                    PageWidth = 1280,
                    PageHeight = 2000,
                    Tabbable = 3,
                    Trap = [2],
                    SkipLink = new KeyboardSkipLink(1, "Skip", "main", true, true),
                    Stops =
                    [
                        new KeyboardStop(1, "body > a", "a", "Skip", 8, 0, 60, 20, false, null, KeyboardFocusVisibility.Visible, null, KeyboardObscured.No),
                        new KeyboardStop(2, "#editor", "div", "", 8, 300, 600, 200, false, 0, KeyboardFocusVisibility.None, 0, KeyboardObscured.Partly),
                    ],
                },
            });
            await db.SaveChangesAsync();
        }

        var pages = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/scans/{scanId}/pages");
        Assert.Equal(
            [true, false],
            pages.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("hasKeyboard").GetBoolean()).ToList());

        var keyboard = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/scans/{scanId}/pages/{walkedId}/keyboard");
        Assert.Equal("Home", keyboard.GetProperty("title").GetString());
        Assert.Equal("desktop", keyboard.GetProperty("viewport").GetString());
        Assert.True(keyboard.GetProperty("hasScreenshot").GetBoolean());
        var walk = keyboard.GetProperty("walk");
        Assert.Equal("trapped", walk.GetProperty("end").GetString());
        Assert.Equal(2, walk.GetProperty("stops").GetArrayLength());
        var stop = walk.GetProperty("stops")[1];
        Assert.Equal(("#editor", "none", "partly", 0), (
            stop.GetProperty("selector").GetString(), stop.GetProperty("focusVisible").GetString(),
            stop.GetProperty("obscured").GetString(), stop.GetProperty("tabIndex").GetInt32()));
        Assert.True(walk.GetProperty("skipLink").GetProperty("works").GetBoolean());

        var screenshot = await admin.Http.GetAsync($"/api/scans/{scanId}/pages/{walkedId}/keyboard/screenshot");
        Assert.Equal(HttpStatusCode.OK, screenshot.StatusCode);
        Assert.Equal(Image, await screenshot.Content.ReadAsByteArrayAsync());

        // A page without a walk, a page of another scan, and no session.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/pages/{otherId}/keyboard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/pages/{walkedId}/keyboard")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/pages/{walkedId}/keyboard/screenshot")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/scans/{scanId}/pages/{walkedId}/keyboard")).StatusCode);
    }
}
