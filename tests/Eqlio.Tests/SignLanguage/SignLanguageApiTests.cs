using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.SignLanguage;

/// <summary>
/// The sign-language library through the API: uploading with the type, size and length checks, binding to pages,
/// sections, documents and videos, the list visitors' browsers read, the files and the embeddable player.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class SignLanguageApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Script = "/*! Eqlio visitor toolbar 1.2.3 | AGPL-3.0 */(()=>{})();\n";

    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    private readonly string scriptPath = Path.Combine(Path.GetTempPath(), $"eqlio-toolbar-{Guid.NewGuid():N}.js");
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        await File.WriteAllTextAsync(scriptPath, Script);
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["Toolbar:ScriptPath"] = scriptPath,
            ["SignLanguage:MaxBytes"] = "4096",
            ["SignLanguage:MaxSeconds"] = "60",
        });
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync()
    {
        await app.DisposeAsync();
        File.Delete(scriptPath);
    }

    [Fact]
    public async Task A_video_is_uploaded_bound_to_a_page_and_a_section_and_listed_for_visitors()
    {
        var project = await ProjectAsync();
        var uploaded = await UploadAsync(project, SampleVideos.Mp4(42), "welcome.mp4");
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var video = (await uploaded.Content.ReadFromJsonAsync<VideoDto>(Json))!;
        Assert.Equal(("Welcome", "gsg", "A. Interpreter", "video/mp4", 42.0, "welcome.mp4", "none"),
            (video.Title, video.Language, video.Interpreter, video.ContentType, video.DurationSeconds, video.FileName, video.RenditionStatus));

        var page = await admin.PostAsync($"/api/projects/{project}/sign-language/{video.Id}/bindings", new { kind = "page", url = "https://EXAMPLE.com/" });
        Assert.Equal(HttpStatusCode.Created, page.StatusCode);
        var section = await admin.PostAsync($"/api/projects/{project}/sign-language/{video.Id}/bindings",
            new { kind = "section", url = "https://example.com/contact/", heading = "  Opening   hours " });
        Assert.Equal(HttpStatusCode.Created, section.StatusCode);
        var bound = (await section.Content.ReadFromJsonAsync<VideoDto>(Json))!;
        Assert.Equal(
            [("page", "https://example.com/", null), ("section", "https://example.com/contact", "Opening hours")],
            bound.Bindings.Select(b => (b.Kind, b.Url, b.Heading)));

        var twice = await admin.PostAsync($"/api/projects/{project}/sign-language/{video.Id}/bindings", new { kind = "page", url = "https://example.com" });
        Assert.Equal(HttpStatusCode.BadRequest, twice.StatusCode);

        var library = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/sign-language", Json);
        var coverage = library.GetProperty("coverage");
        Assert.True(coverage.GetProperty("homePageCovered").GetBoolean());
        Assert.Equal(2, coverage.GetProperty("pages").GetArrayLength());

        // The list for the toolbar: no session, any origin, no cookie.
        var visitor = app.NewClient().Http;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/sign-language/{project}/manifest.json");
        request.Headers.Add("Origin", "https://example.com");
        var manifest = await visitor.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, manifest.StatusCode);
        Assert.Equal("*", manifest.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(manifest.Headers.Contains("Set-Cookie"));
        var listed = (await manifest.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("videos").EnumerateArray().Single();
        Assert.Equal("gsg", listed.GetProperty("lang").GetString());
        Assert.Equal($"videos/{video.Id}/original.mp4", listed.GetProperty("sources")[0].GetProperty("src").GetString());
        Assert.Equal("Opening hours", listed.GetProperty("bindings")[1].GetProperty("heading").GetString());

        // The file, in ranges, as a video element asks for it.
        var range = new HttpRequestMessage(HttpMethod.Get, $"/sign-language/{project}/videos/{video.Id}/original.mp4");
        range.Headers.Range = new RangeHeaderValue(0, 7);
        var part = await visitor.SendAsync(range);
        Assert.Equal(HttpStatusCode.PartialContent, part.StatusCode);
        Assert.Equal("video/mp4", part.Content.Headers.ContentType?.MediaType);
        Assert.Equal(SampleVideos.Mp4(42)[..8], await part.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/sign-language/{project}/videos/{video.Id}/720.mp4")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/sign-language/{Guid.NewGuid()}/videos/{video.Id}/original.mp4")).StatusCode);

        // The player may be framed by any site and loads only the toolbar script from here.
        var player = await visitor.GetAsync($"/sign-language/{project}/videos/{video.Id}/player?lang=de");
        Assert.Equal(HttpStatusCode.OK, player.StatusCode);
        var policy = player.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("frame-ancestors *", policy, StringComparison.Ordinal);
        Assert.Contains("default-src 'none'", policy, StringComparison.Ordinal);
        Assert.False(player.Headers.Contains("X-Frame-Options"));
        var html = await player.Content.ReadAsStringAsync();
        Assert.Contains("<html lang=\"de\">", html, StringComparison.Ordinal);
        Assert.Contains($"data-eqlio-sign-video=\"{video.Id}\"", html, StringComparison.Ordinal);
        Assert.Contains("data-toolbar=\"off\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("http", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Files_of_another_type_and_files_over_the_limits_are_refused()
    {
        var project = await ProjectAsync();
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];

        await AssertRefusedAsync(await UploadAsync(project, png, "video.mp4"), "file", "Use an MP4 or WebM video.");
        await AssertRefusedAsync(await UploadAsync(project, SampleVideos.Mp4(3, "avif"), "image.mp4"), "file", "Use an MP4 or WebM video.");
        await AssertRefusedAsync(await UploadAsync(project, [.. SampleVideos.Mp4(3), .. new byte[5000]], "big.mp4"), "file", "The file is larger than 4 KB.");
        await AssertRefusedAsync(await UploadAsync(project, SampleVideos.Mp4(61), "long.mp4"), "file", "The video is longer than 1 minute.");
        await AssertRefusedAsync(await UploadAsync(project, SampleVideos.Webm(3), "no-text.webm", transcript: " "), "transcript", "Enter the text the video signs.");
        await AssertRefusedAsync(await UploadAsync(project, SampleVideos.Webm(3), "x.webm", language: "xx"), "language", null);

        // Nothing of the refused files stays behind.
        var library = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/sign-language", Json);
        Assert.Equal(0, library.GetProperty("videos").GetArrayLength());
        var stored = Path.Combine(app.StoragePath, "sign-language");
        Assert.False(Directory.Exists(stored) && Directory.EnumerateFiles(stored, "*", SearchOption.AllDirectories).Any());
        var temporary = Path.Combine(app.StoragePath, "tmp");
        Assert.False(Directory.Exists(temporary) && Directory.EnumerateFiles(temporary).Any());

        var webm = await UploadAsync(project, SampleVideos.Webm(null), "recorded.webm");
        Assert.Equal(HttpStatusCode.Created, webm.StatusCode);
        Assert.Null((await webm.Content.ReadFromJsonAsync<VideoDto>(Json))!.DurationSeconds);
    }

    [Fact]
    public async Task Bindings_are_checked_and_deleting_a_video_removes_its_files()
    {
        var project = await ProjectAsync();
        var video = (await (await UploadAsync(project, SampleVideos.Mp4(5), "v.mp4")).Content.ReadFromJsonAsync<VideoDto>(Json))!;
        var bindings = $"/api/projects/{project}/sign-language/{video.Id}/bindings";

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(bindings, new { kind = "page", url = "/relative" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(bindings, new { kind = "section", url = "https://example.com/" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(bindings, new { kind = "section", url = "https://example.com/", selector = "#a", heading = "A" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(bindings, new { kind = "section", url = "https://example.com/", selector = "a{color:red}" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync(bindings, new { kind = "section", url = "https://example.com/", selector = "main > section:nth-of-type(2)" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync(bindings, new { kind = "document", url = "https://example.com/files/report.pdf" })).StatusCode);
        var withVideo = await admin.PostAsync(bindings, new { kind = "video", url = "https://example.com/media/intro.mp4" });
        Assert.Equal(HttpStatusCode.Created, withVideo.StatusCode);
        var bound = (await withVideo.Content.ReadFromJsonAsync<VideoDto>(Json))!;
        Assert.Equal(["section", "document", "video"], bound.Bindings.Select(b => b.Kind));

        var removed = await admin.DeleteAsync($"{bindings}/{bound.Bindings[1].Id}");
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        Assert.Equal(["section", "video"], (await removed.Content.ReadFromJsonAsync<VideoDto>(Json))!.Bindings.Select(b => b.Kind));

        var updated = await admin.PutAsync($"/api/projects/{project}/sign-language/{video.Id}",
            new { title = "Renamed", language = "tsm", interpreter = "", transcript = "Hoş geldiniz." });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(("Renamed", "tsm", (string?)null), ((await updated.Content.ReadFromJsonAsync<VideoDto>(Json))!) is var v ? (v.Title, v.Language, v.Interpreter) : default);

        var directory = Path.Combine(app.StoragePath, "sign-language", project.ToString("N"), video.Id.ToString("N"));
        Assert.True(File.Exists(Path.Combine(directory, "original.mp4")));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/sign-language/{video.Id}")).StatusCode);
        Assert.False(Directory.Exists(directory));
        Assert.Equal(HttpStatusCode.NotFound, (await app.NewClient().Http.GetAsync($"/sign-language/{project}/videos/{video.Id}/original.mp4")).StatusCode);
    }

    [Fact]
    public async Task Deleting_the_project_removes_its_videos()
    {
        var project = await ProjectAsync();
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(project, SampleVideos.Mp4(5), "v.mp4")).StatusCode);
        var directory = Path.Combine(app.StoragePath, "sign-language", project.ToString("N"));
        Assert.True(Directory.Exists(directory));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}")).StatusCode);
        Assert.False(Directory.Exists(directory));
        Assert.Equal(HttpStatusCode.NotFound, (await app.NewClient().Http.GetAsync($"/sign-language/{project}/manifest.json")).StatusCode);
    }

    private static async Task AssertRefusedAsync(HttpResponseMessage response, string field, string? message)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("errors");
        Assert.True(errors.TryGetProperty(field, out var messages), errors.ToString());
        if (message is not null)
        {
            Assert.Equal(message, messages[0].GetString());
        }
    }

    private async Task<Guid> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<IdOnly>(Json))!.Id;
    }

    private Task<HttpResponseMessage> UploadAsync(
        Guid project, byte[] content, string name, string transcript = "Welcome to our site.", string language = "gsg")
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Welcome"), "title" },
            { new StringContent(language), "language" },
            { new StringContent("A. Interpreter"), "interpreter" },
            { new StringContent(transcript), "transcript" },
        };
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        form.Add(file, "file", name);
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project}/sign-language") { Content = form };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    private sealed record IdOnly(Guid Id);

    private sealed record BindingDto(long Id, string Kind, string Url, string? Selector, string? Heading);

    private sealed record VideoDto(
        Guid Id, string Title, string Language, string? Interpreter, string ContentType, double? DurationSeconds, string FileName,
        string RenditionStatus, List<BindingDto> Bindings);
}

/// <summary>
/// Smaller copies made by a real ffmpeg. Runs only when <c>EQLIO_TEST_FFMPEG</c> names the program, because ffmpeg is
/// not part of the images or of the build machine.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class SignLanguageRenditionTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Copies_are_made_with_ffmpeg_and_listed_for_visitors()
    {
        var ffmpeg = Environment.GetEnvironmentVariable("EQLIO_TEST_FFMPEG");
        if (string.IsNullOrEmpty(ffmpeg))
        {
            // Nothing to check without the program.
            return;
        }

        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["SignLanguage:Ffmpeg"] = ffmpeg,
            ["SignLanguage:Heights:0"] = "360",
            ["SignLanguage:Heights:1"] = "180",
        });
        var admin = await app.AdminClientAsync();
        var project = (await (await admin.PostAsync("/api/projects", new { name = "Site", baseUrl = "https://example.com/" }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var form = new MultipartFormDataContent
        {
            { new StringContent("Welcome"), "title" },
            { new StringContent("tsm"), "language" },
            { new StringContent("Hoş geldiniz."), "transcript" },
        };
        form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "SignLanguage", "sample.mp4"))), "file", "sample.mp4");
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project}/sign-language") { Content = form };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        var uploaded = await admin.Http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var created = await uploaded.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pending", created.GetProperty("renditionStatus").GetString());
        Assert.Equal(3.0, created.GetProperty("durationSeconds").GetDouble(), 1);

        JsonElement video = default;
        for (var i = 0; i < 120; i++)
        {
            video = (await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/sign-language")).GetProperty("videos")[0];
            if (video.GetProperty("renditionStatus").GetString() != "pending")
            {
                break;
            }

            await Task.Delay(500);
        }

        Assert.Equal("done", video.GetProperty("renditionStatus").GetString());
        Assert.Equal([360, 180], video.GetProperty("renditions").EnumerateArray().Select(r => r.GetProperty("height").GetInt32()));

        var manifest = await app.NewClient().Http.GetFromJsonAsync<JsonElement>($"/sign-language/{project}/manifest.json");
        var sources = manifest.GetProperty("videos")[0].GetProperty("sources").EnumerateArray().Select(s => s.GetProperty("src").GetString()).ToList();
        Assert.Equal(3, sources.Count);
        var copy = await app.NewClient().Http.GetAsync($"/sign-language/{project}/{sources[2]}");
        Assert.Equal(HttpStatusCode.OK, copy.StatusCode);
        await using var stream = new MemoryStream(await copy.Content.ReadAsByteArrayAsync());
        Assert.Equal("video/mp4", Eqlio.Core.SignLanguage.SignLanguageFile.Read(stream)?.ContentType);
    }
}
