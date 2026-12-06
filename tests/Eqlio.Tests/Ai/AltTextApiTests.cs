using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Ai;

/// <summary>
/// Alternative-text suggestions through the API. The worker's step (taking the image from the page) is played by
/// <see cref="FakeQueue"/>; the real one in a browser is covered by <c>AltTextCaptureTests</c>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AltTextApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly string LongAlt = string.Join(' ', Enumerable.Repeat("a long description of a photo", 6));

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 0xFF, 0xD9];

    private readonly FakeAiProvider fake = new();
    private readonly FakeQueue.Calls calls = new();
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Ai:RetryDelay"] = "00:00:00.010" })
        {
            TestServices = services =>
            {
                services.AddHttpClient(Eqlio.Core.Ai.AiService.HttpClientName).ConfigurePrimaryHttpMessageHandler(fake.Handler);
                services.AddSingleton(calls);
                services.AddScoped<IAltTextQueue, FakeQueue>();
            },
        };
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    private static string Answer(string role, string alt, string note = "It is the only content of the link.", string longDescription = "") =>
        $"<role>{role}</role>\n<alt>{alt}</alt>\n<long_description>{longDescription}</long_description>\n<note>{note}</note>";

    [Fact]
    public async Task The_images_with_a_missing_or_doubtful_alternative_are_listed()
    {
        var (scanId, _) = await StoreScanAsync();
        var list = await ListAsync(scanId);

        Assert.False(list["enabled"]!.GetValue<bool>());
        Assert.False(list["signInRequired"]!.GetValue<bool>());
        var images = list["images"]!.AsArray();
        Assert.Equal(
            ["#logo:missing", "#file:fileName", "#generic:generic", "#long:tooLong"],
            images.Select(i => $"{i!["selector"]}:{i["reason"]}"));
        Assert.Equal("tr", images[0]!["pageLanguage"]!.GetValue<string>());
        Assert.True(images[0]!["inLink"]!.GetValue<bool>());
        Assert.Null(images[0]!["suggestion"]);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/alt-text")).StatusCode);
    }

    [Fact]
    public async Task Without_a_model_for_the_task_nothing_is_queued_or_sent()
    {
        var (scanId, pageId) = await StoreScanAsync();
        var refused = await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true, lang = "en" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("notConfigured", (await refused.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());

        // A model for another task does not switch this one on.
        await UseModelAsync("explain");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true })).StatusCode);
        Assert.False((await ListAsync(scanId))["enabled"]!.GetValue<bool>());
        Assert.Empty(calls.Captured);
        Assert.Empty(fake.Requests);

        await UseModelAsync("altText");
        Assert.True((await ListAsync(scanId))["enabled"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { lang = "en" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true, lang = "pt" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(
            $"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#fine" } } })).StatusCode);
        Assert.Empty(calls.Captured);
    }

    [Fact]
    public async Task A_suggestion_is_written_in_the_page_language_with_the_image_and_is_a_draft()
    {
        await UseModelAsync("altText");
        var (scanId, pageId) = await StoreScanAsync();
        fake.Answer = _ => Answer("functional", "Ana sayfa", "Bağlantının tek içeriği.");

        var queued = await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } }, lang = "de" });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        Assert.Equal(1, (await queued.Content.ReadFromJsonAsync<JsonObject>())!["queued"]!.GetValue<int>());

        var listed = (await ListAsync(scanId))["images"]!.AsArray().Single(i => i!["selector"]!.GetValue<string>() == "#logo")!;
        Assert.Equal("queued", listed["suggestion"]!["status"]!.GetValue<string>());

        // Asking again while it is waiting queues nothing more, unless it has waited so long that its job was lost.
        var again = await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } } });
        Assert.Equal(1, (await again.Content.ReadFromJsonAsync<JsonObject>())!["skipped"]!.GetValue<int>());
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().AltTextSuggestions
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.UpdatedAt, DateTimeOffset.UtcNow.AddHours(-1)));
        }

        var stale = await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true, lang = "de" });
        Assert.Equal(4, (await stale.Content.ReadFromJsonAsync<JsonObject>())!["queued"]!.GetValue<int>());
        calls.Captured.RemoveRange(1, calls.Captured.Count - 1);

        await CaptureAndSuggestAsync();

        var sent = Assert.Single(fake.Requests).Body!;
        var system = sent["messages"]![0]!["content"]!.GetValue<string>();
        Assert.Contains("write it in Turkish", system, StringComparison.Ordinal);
        Assert.Contains("in German on why", system, StringComparison.Ordinal);
        var parts = sent["messages"]![1]!["content"]!.AsArray();
        Assert.Equal("image_url", parts[0]!["type"]!.GetValue<string>());
        Assert.Equal("data:image/jpeg;base64," + Convert.ToBase64String(Jpeg), parts[0]!["image_url"]!["url"]!.GetValue<string>());
        Assert.Contains("It has no text alternative.", parts[1]!["text"]!.GetValue<string>(), StringComparison.Ordinal);

        var suggestion = (await ListAsync(scanId))["images"]!.AsArray().Single(i => i!["selector"]!.GetValue<string>() == "#logo")!["suggestion"]!;
        Assert.Equal("ready", suggestion["status"]!.GetValue<string>());
        Assert.Equal("functional", suggestion["role"]!.GetValue<string>());
        Assert.Equal("Ana sayfa", suggestion["suggestedAlt"]!.GetValue<string>());
        Assert.Equal("tr", suggestion["language"]!.GetValue<string>());
        Assert.Equal("draft", suggestion["review"]!.GetValue<string>());
        Assert.Equal("small-model", suggestion["model"]!.GetValue<string>());
        Assert.True(suggestion["hasImage"]!.GetValue<bool>());

        var image = await admin.Http.GetAsync($"/api/alt-text/{suggestion["id"]}/image");
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal(Jpeg, await image.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Images_of_a_site_behind_a_sign_in_are_not_sent_without_a_separate_confirmation()
    {
        await UseModelAsync("altText");
        var (scanId, pageId) = await StoreScanAsync(signIn: true);
        fake.Answer = _ => Answer("informative", "A chart of sales");
        Assert.True((await ListAsync(scanId))["signInRequired"]!.GetValue<bool>());

        foreach (var body in new object[]
        {
            new { all = true, lang = "en" },
            new { items = new[] { new { pageId, selector = "#logo" } }, lang = "en", confirmSignedIn = false },
        })
        {
            var refused = await admin.PostAsync($"/api/scans/{scanId}/alt-text", body);
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            Assert.Equal("signInConfirmationRequired", (await refused.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());
        }

        Assert.Empty(calls.Captured);
        await CaptureAndSuggestAsync();
        Assert.Empty(fake.Requests);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().AltTextSuggestions.CountAsync());
        }

        var confirmed = await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true, lang = "en", confirmSignedIn = true });
        Assert.Equal(HttpStatusCode.Accepted, confirmed.StatusCode);
        Assert.Equal(4, (await confirmed.Content.ReadFromJsonAsync<JsonObject>())!["queued"]!.GetValue<int>());
        await CaptureAndSuggestAsync();
        Assert.Equal(4, fake.Requests.Count);
    }

    [Fact]
    public async Task Suggestions_are_approved_changed_or_rejected_and_only_approved_ones_are_exported()
    {
        await UseModelAsync("altText");
        var (scanId, _) = await StoreScanAsync();
        fake.Answer = request =>
        {
            var text = request.Body!["messages"]![1]!["content"]![1]!["text"]!.GetValue<string>();
            return text.Contains("Ornament", StringComparison.Ordinal)
                ? Answer("decorative", "should be dropped", "It only decorates.")
                : text.Contains("Sales by month", StringComparison.Ordinal)
                    ? Answer("complex", "Sales rose each month", longDescription: "January 10, February 20.")
                    : Answer("informative", "=A red bicycle");
        };
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { all = true, lang = "en" })).StatusCode);
        await CaptureAndSuggestAsync();

        var images = (await ListAsync(scanId))["images"]!.AsArray();
        JsonNode Suggestion(string selector) => images.Single(i => i!["selector"]!.GetValue<string>() == selector)!["suggestion"]!;
        Assert.Equal("decorative", Suggestion("#file")["role"]!.GetValue<string>());
        Assert.Equal(string.Empty, Suggestion("#file")["suggestedAlt"]!.GetValue<string>());
        Assert.Equal("complex", Suggestion("#generic")["role"]!.GetValue<string>());
        Assert.Equal("January 10, February 20.", Suggestion("#generic")["longDescription"]!.GetValue<string>());

        var edited = await admin.PutAsync($"/api/alt-text/{Suggestion("#logo")["id"]}/review", new { review = "approved", alt = "  Home page  " });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var editedBody = (await edited.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.Equal("approved", editedBody["review"]!.GetValue<string>());
        Assert.Equal("Home page", editedBody["approvedAlt"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/alt-text/{Suggestion("#file")["id"]}/review", new { review = "approved" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/alt-text/{Suggestion("#long")["id"]}/review", new { review = "approved" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/alt-text/{Suggestion("#generic")["id"]}/review", new { review = "rejected" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/alt-text/{Suggestion("#generic")["id"]}/review", new { review = "maybe" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync(
            $"/api/alt-text/{Suggestion("#generic")["id"]}/review", new { review = "approved", alt = new string('a', 1001) })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/alt-text/{Guid.NewGuid()}/review", new { review = "approved" })).StatusCode);

        var export = await admin.Http.GetAsync($"/api/scans/{scanId}/alt-text/export?lang=en");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var bytes = await export.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("page,selector,image,current_alt,approved_alt,role,long_description,language,reviewed_utc", lines[0]);
        Assert.Equal(4, lines.Length);
        Assert.Contains(lines, l => l.StartsWith("https://example.com/,#logo,https://example.com/logo.png,,Home page,functional,", StringComparison.Ordinal)
            || l.StartsWith("https://example.com/,#logo,https://example.com/logo.png,,Home page,informative,", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains(",,decorative,", StringComparison.Ordinal));
        // A suggestion that starts like a formula stays text in a spreadsheet.
        Assert.Contains(lines, l => l.Contains(",'=A red bicycle,informative,", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains("#generic", StringComparison.Ordinal));

        // Back to a draft takes it out of the export.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/alt-text/{Suggestion("#logo")["id"]}/review", new { review = "draft" })).StatusCode);
        var after = Encoding.UTF8.GetString(await (await admin.Http.GetAsync($"/api/scans/{scanId}/alt-text/export")).Content.ReadAsByteArrayAsync());
        Assert.DoesNotContain("#logo", after, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_link_s_only_image_called_decorative_is_asked_for_once_more()
    {
        await UseModelAsync("altText");
        var (scanId, pageId) = await StoreScanAsync();
        fake.Answer = _ => fake.Requests.Count == 1 ? Answer("decorative", string.Empty, "A logo.") : Answer("functional", "Example home page");
        await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } } });
        await CaptureAndSuggestAsync();

        Assert.Equal(2, fake.Requests.Count);
        var first = fake.Requests.First().Body!["messages"]![1]!["content"]![1]!["text"]!.GetValue<string>();
        Assert.Contains("Fact: the image is the only content of a link", first, StringComparison.Ordinal);
        var second = fake.Requests.Last().Body!["messages"]!.AsArray();
        Assert.Equal("assistant", second[2]!["role"]!.GetValue<string>());
        Assert.Contains("cannot be decorative", second[3]!["content"]!.GetValue<string>(), StringComparison.Ordinal);
        var suggestion = (await ListAsync(scanId))["images"]![0]!["suggestion"]!;
        Assert.Equal(("functional", "Example home page"), (suggestion["role"]!.GetValue<string>(), suggestion["suggestedAlt"]!.GetValue<string>()));

        // Decorative twice cannot be used.
        fake.Answer = _ => Answer("decorative", string.Empty);
        await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } } });
        await CaptureAndSuggestAsync();
        Assert.Equal(4, fake.Requests.Count);
        Assert.Equal("unreadable", (await ListAsync(scanId))["images"]![0]!["suggestion"]!["error"]!.GetValue<string>());
    }

    [Fact]
    public async Task An_unusable_answer_or_a_failing_provider_marks_the_suggestion_failed()
    {
        await UseModelAsync("altText");
        var (scanId, pageId) = await StoreScanAsync();
        fake.Answer = _ => "I cannot see images.";
        await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } } });
        await CaptureAndSuggestAsync();
        var suggestion = (await ListAsync(scanId))["images"]![0]!["suggestion"]!;
        Assert.Equal(("failed", "unreadable"), (suggestion["status"]!.GetValue<string>(), suggestion["error"]!.GetValue<string>()));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync($"/api/alt-text/{suggestion["id"]}/review", new { review = "approved" })).StatusCode);

        fake.Answer = null;
        for (var i = 0; i < 3; i++)
        {
            fake.Failures.Enqueue(HttpStatusCode.InternalServerError);
        }

        await admin.PostAsync($"/api/scans/{scanId}/alt-text", new { items = new[] { new { pageId, selector = "#logo" } } });
        await CaptureAndSuggestAsync();
        suggestion = (await ListAsync(scanId))["images"]![0]!["suggestion"]!;
        Assert.Equal(("failed", "requestFailed"), (suggestion["status"]!.GetValue<string>(), suggestion["error"]!.GetValue<string>()));
    }

    private async Task<JsonObject> ListAsync(Guid scanId)
    {
        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/alt-text");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    /// <summary>Plays the worker for every queued image, then runs the API's job that asks the model.</summary>
    private async Task CaptureAndSuggestAsync()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var evidence = scope.ServiceProvider.GetRequiredService<EvidenceStore>();
        var ids = calls.Captured.SelectMany(batch => batch).ToArray();
        calls.Captured.Clear();
        var queued = await db.AltTextSuggestions.Where(s => ids.Contains(s.Id) && s.Status == AltTextStatus.Queued).ToListAsync();
        foreach (var suggestion in queued)
        {
            suggestion.ImagePath = await evidence.WriteAsync(EvidenceStore.AltTextPathFor(suggestion.ScanId, suggestion.Id), Jpeg, CancellationToken.None);
            suggestion.Context = new AltTextContext
            {
                PageTitle = "Home",
                Language = "tr",
                Control = suggestion.Selector == "#logo" ? "link" : null,
                LinkTarget = suggestion.Selector == "#logo" ? "https://example.com/" : null,
                Caption = suggestion.Selector switch
                {
                    "#file" => "Ornament",
                    "#generic" => "Sales by month",
                    _ => null,
                },
                Width = 120,
                Height = 80,
            };
            suggestion.Status = AltTextStatus.Suggesting;
        }

        await db.SaveChangesAsync();
        await scope.ServiceProvider.GetRequiredService<IAltTextSuggester>().SuggestAsync([.. queued.Select(s => s.Id)], CancellationToken.None);
    }

    private async Task UseModelAsync(string task)
    {
        var created = await admin.PostAsync("/api/ai/providers", new { name = $"Local {Guid.NewGuid():N}", kind = "openAiCompatible", baseUrl = "http://local.test/v1" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
        var body = new JsonObject { [task] = new JsonObject { ["providerId"] = id, ["model"] = "small-model" } };
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/ai/tasks", body)).StatusCode);
    }

    private async Task<(Guid ScanId, long PageId)> StoreScanAsync(bool signIn = false)
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        if (signIn)
        {
            var project = await db.Projects.FirstAsync(p => p.Id == projectId);
            project.Authentication = new SiteAuthentication
            {
                Cipher = "not read here",
                Origin = "https://example.com",
                HeaderNames = ["Authorization"],
                UpdatedAt = DateTimeOffset.UtcNow,
            };
        }

        var page = new ScanPage { ScanId = scanId, Url = "https://example.com/", Title = "Home", Sequence = 1, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();
        db.ScanPageInventories.Add(new ScanPageInventory
        {
            PageId = page.Id,
            Data = new PageInventory
            {
                Language = "tr-TR",
                Title = "Home",
                Images =
                [
                    new InventoryImage("#logo", "img", "https://example.com/logo.png", null, null, false, true, string.Empty),
                    new InventoryImage("#fine", "img", "https://example.com/a.png", "A red bicycle against a wall", "A red bicycle against a wall", false, false, null),
                    new InventoryImage("#file", "img", "https://example.com/IMG_2041.jpg", "IMG_2041.jpg", "IMG_2041.jpg", false, false, null),
                    new InventoryImage("#generic", "img", "https://example.com/chart.png", "Resim", "Resim", false, false, null),
                    new InventoryImage("#long", "img", "https://example.com/b.png", LongAlt, LongAlt, false, false, null),
                    new InventoryImage("#decorative", "img", "https://example.com/c.png", string.Empty, string.Empty, true, false, null),
                    new InventoryImage("#map area", "area", null, null, null, false, true, null),
                ],
            },
        });
        await db.SaveChangesAsync();
        return (scanId, page.Id);
    }

    /// <summary>Records the batches the API queues for the worker; the worker's step itself is played by the test.</summary>
    public sealed class FakeQueue(FakeQueue.Calls calls) : IAltTextQueue
    {
        public sealed class Calls
        {
            public List<IReadOnlyList<Guid>> Captured { get; } = [];
        }

        public void Capture(IReadOnlyList<Guid> suggestionIds) => calls.Captured.Add(suggestionIds);

        public void Suggest(IReadOnlyList<Guid> suggestionIds)
        {
        }
    }
}
