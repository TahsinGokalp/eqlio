using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Api.Accounts;
using Eqlio.Api.AudioVersions;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.AudioVersions;

/// <summary>
/// Audio versions through the API: made from a PDF, refused for a scanned one, corrected and confirmed, listened to,
/// shared by link without a session, exported, and given server-made audio by a speech engine (a stand-in for Piper).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed partial class AudioVersionApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    private readonly FakePiper piper = new();
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["AudioVersions:MaxBytes"] = "200000",
            ["AudioVersions:Speech:Engine"] = "piper",
            ["AudioVersions:Speech:Url"] = "http://piper.test:5000",
            ["AudioVersions:Speech:Voices:en"] = "en_GB-alba-medium",
            ["AudioVersions:Speech:Voices:tr"] = "tr_TR-dfki-medium",
        })
        {
            TestServices = services => services.AddHttpClient(SpeechEngine.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => piper),
        };
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task A_pdf_with_headings_becomes_sections_that_are_confirmed_listened_to_and_shared_without_a_session()
    {
        var project = await ProjectAsync();
        var created = await UploadAsync(project, SamplePdfs.WithHeadings(), "report.pdf", language: "en");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var version = (await created.Content.ReadFromJsonAsync<VersionDto>(Json))!;
        Assert.Equal(("Annual report", "en", "pdf", false, "none"), (version.Title, version.Language, version.Source, version.Confirmed, version.AudioStatus));
        Assert.Equal(["Annual report 2026", "Services", "Contact"], version.Sections.Select(s => s.Heading));

        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audio-versions", Json);
        Assert.Equal(1, list.GetProperty("items").GetArrayLength());
        var speech = list.GetProperty("speech");
        Assert.Equal(("piper", "piper.test:5000"), (speech.GetProperty("engine").GetString(), speech.GetProperty("host").GetString()));
        Assert.Equal(["en", "tr"], speech.GetProperty("languages").EnumerateArray().Select(l => l.GetString()));

        // The listening page: the whole text, the sections and its own policy.
        var page = await admin.Http.GetAsync(version.PagePath);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("script-src 'sha256-", page.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("<html lang=\"en\">", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"#section-2\" data-section=\"1\">Services</a>", html, StringComparison.Ordinal);
        Assert.Contains("data-testid=\"unconfirmed\"", html, StringComparison.Ordinal);
        Assert.Contains("does not replace an accessible document", html, StringComparison.Ordinal);

        // Only a confirmed version is shared.
        var shares = $"/api/projects/{project}/audio-versions/{version.Id}/shares";
        var early = await admin.PostAsync(shares, new { });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("notConfirmed", (await early.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // The person checking it renames a heading, moves the last section up and confirms it.
        var sections = version.Sections.Select(s => new { heading = s.Heading, level = s.Level, text = s.Text }).ToList();
        sections[2] = sections[2] with { heading = "Contact us" };
        (sections[1], sections[2]) = (sections[2], sections[1]);
        var updated = await admin.PutAsync($"/api/projects/{project}/audio-versions/{version.Id}",
            new { title = "Annual report 2026", language = "en-GB", sections, confirmed = true });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        version = (await updated.Content.ReadFromJsonAsync<VersionDto>(Json))!;
        Assert.Equal(("en-GB", true), (version.Language, version.Confirmed));
        Assert.Equal(["Annual report 2026", "Contact us", "Services"], version.Sections.Select(s => s.Heading));

        var shared = await admin.PostAsync(shares, new { expiresInDays = 7 });
        Assert.Equal(HttpStatusCode.Created, shared.StatusCode);
        var link = (await shared.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("path").GetString()!;
        var listed = (await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/report-shares", Json)).GetProperty("items").EnumerateArray().Single();
        Assert.Equal(("audioVersion", "Annual report 2026", "en-GB"),
            (listed.GetProperty("kind").GetString(), listed.GetProperty("title").GetString(), listed.GetProperty("language").GetString()));

        var visitor = app.NewClient().Http;
        var opened = await visitor.GetAsync(link);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        Assert.Equal("no-store", opened.Headers.CacheControl!.ToString());
        Assert.Contains("script-src 'sha256-", opened.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
        var sharedHtml = await opened.Content.ReadAsStringAsync();
        Assert.Contains("<h3 id=\"heading-2\"><span class=\"unit\" data-unit=\"", sharedHtml, StringComparison.Ordinal);
        Assert.Contains("Contact us", sharedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-testid=\"unconfirmed\"", sharedHtml, StringComparison.Ordinal);

        // Unconfirmed again, the link shows nothing until it is confirmed.
        await admin.PutAsync($"/api/projects/{project}/audio-versions/{version.Id}",
            new { title = version.Title, language = version.Language, sections, confirmed = false });
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(link)).StatusCode);

        // The exported page is the same page in one file.
        var export = await admin.Http.GetAsync($"/api/projects/{project}/audio-versions/{version.Id}/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("annual-report-2026-audio.html", export.Content.Headers.ContentDisposition!.FileName);
        Assert.Contains("<nav aria-labelledby=\"toc-heading\">", await export.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_scanned_pdf_is_refused_with_a_reason_and_other_unreadable_files_too()
    {
        var project = await ProjectAsync();
        await AssertRefusedAsync(await UploadAsync(project, SamplePdfs.Scanned(), "scan.pdf"), "scanned");
        await AssertRefusedAsync(await UploadAsync(project, SamplePdfs.Empty(), "empty.pdf"), "noText");
        await AssertRefusedAsync(await UploadAsync(project, "not a pdf"u8.ToArray(), "broken.pdf"), "unreadable");

        var tooLarge = await UploadAsync(project, new byte[300_000], "big.pdf");
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        var binary = await UploadAsync(project, [0xFF, 0xFE, 0x00, 0x01], "file.bin");
        Assert.Equal(HttpStatusCode.BadRequest, binary.StatusCode);

        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audio-versions", Json);
        Assert.Equal(0, list.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Pasted_markdown_and_an_html_file_become_versions_and_edits_are_checked()
    {
        var project = await ProjectAsync();
        var noLanguage = await admin.PostAsync($"/api/projects/{project}/audio-versions/text", new { text = "# Başlık\n\nMetin.", format = "markdown" });
        Assert.Equal(HttpStatusCode.BadRequest, noLanguage.StatusCode);

        var markdown = await admin.PostAsync($"/api/projects/{project}/audio-versions/text", new { text = "# Başvuru\n\nFormu doldurun.", format = "markdown", language = "tr" });
        Assert.Equal(HttpStatusCode.Created, markdown.StatusCode);
        var version = (await markdown.Content.ReadFromJsonAsync<VersionDto>(Json))!;
        Assert.Equal(("Başvuru", "tr", "markdown"), (version.Title, version.Language, version.Source));

        var html = await UploadAsync(project, "<html lang=\"de\"><title>Kontakt</title><h1>Kontakt</h1><p>Schreiben Sie uns.</p></html>"u8.ToArray(), "kontakt.html", language: null);
        Assert.Equal(HttpStatusCode.Created, html.StatusCode);
        var german = (await html.Content.ReadFromJsonAsync<VersionDto>(Json))!;
        Assert.Equal(("Kontakt", "de", "html", "kontakt.html"), (german.Title, german.Language, german.Source, german.FileName));

        var path = $"/api/projects/{project}/audio-versions/{version.Id}";
        var bad = await admin.PutAsync(path, new
        {
            title = " ",
            language = "not a language",
            sections = new[] { new { heading = (string?)null, level = 1, text = "  " } },
            confirmed = true,
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var errors = (await bad.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal(["language", "sections[0].text", "title"], errors.EnumerateObject().Select(e => e.Name).Order(StringComparer.Ordinal));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task The_speech_engine_makes_one_file_per_sentence_which_the_page_the_export_and_a_protected_link_play()
    {
        var project = await ProjectAsync();
        var version = (await (await admin.PostAsync($"/api/projects/{project}/audio-versions/text",
            new { text = "# Giriş\n\nBirinci cümle. İkinci cümle.", format = "markdown", language = "tr" })).Content.ReadFromJsonAsync<VersionDto>(Json))!;
        var path = $"/api/projects/{project}/audio-versions/{version.Id}";
        Assert.Equal(3, version.Units);
        Assert.Empty(piper.Requests);

        var german = (await (await admin.PostAsync($"/api/projects/{project}/audio-versions/text",
            new { text = "Hallo.", language = "de" })).Content.ReadFromJsonAsync<VersionDto>(Json))!;
        var noVoice = await admin.PostAsync($"/api/projects/{project}/audio-versions/{german.Id}/audio", new { });
        Assert.Equal(HttpStatusCode.Conflict, noVoice.StatusCode);
        Assert.Equal("noVoice", (await noVoice.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"{path}/audio", new { })).StatusCode);
        version = await WaitForAudioAsync(path);
        Assert.Equal(("done", "tr_TR-dfki-medium"), (version.AudioStatus, version.AudioVoice));
        Assert.Equal(
            ["Giriş|tr_TR-dfki-medium", "Birinci cümle.|tr_TR-dfki-medium", "İkinci cümle.|tr_TR-dfki-medium"],
            piper.Requests.ToList());

        var sound = await admin.Http.GetAsync($"{path}/audio/1");
        Assert.Equal(HttpStatusCode.OK, sound.StatusCode);
        Assert.Equal("audio/wav", sound.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{path}/audio/3")).StatusCode);
        var page = await (await admin.Http.GetAsync(version.PagePath)).Content.ReadAsStringAsync();
        Assert.Contains($"\"base\":\"/api/projects/{project}/audio-versions/{version.Id}/audio/\"", page, StringComparison.Ordinal);
        Assert.Contains("tr_TR-dfki-medium", page, StringComparison.Ordinal);

        var export = await (await admin.Http.GetAsync($"{path}/export?audio=true")).Content.ReadAsStringAsync();
        Assert.Equal(3, Regex.Count(export, "data:audio/wav;base64,"));

        // Behind a password, the shared page's audio needs the token the page was given.
        var sections = version.Sections.Select(s => new { heading = s.Heading, level = s.Level, text = s.Text }).ToArray();
        await admin.PutAsync(path, new { title = version.Title, language = version.Language, sections, confirmed = true });
        var created = await admin.PostAsync($"{path}/shares", new { password = "a long password" });
        var link = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("path").GetString()!;
        var visitor = app.NewClient().Http;
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(link + "/audio/0")).StatusCode);
        var unlocked = await visitor.PostAsync(link, new FormUrlEncodedContent(new Dictionary<string, string> { ["password"] = "a long password" }));
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
        var shared = await unlocked.Content.ReadAsStringAsync();
        var suffix = SuffixPattern().Match(shared).Groups["suffix"].Value;
        Assert.StartsWith("?k=", suffix, StringComparison.Ordinal);
        var played = await visitor.GetAsync(link + "/audio/0" + JsonSerializer.Deserialize<string>($"\"{suffix}\""));
        Assert.Equal(HttpStatusCode.OK, played.StatusCode);
        Assert.Equal("audio/wav", played.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(link + "/audio/0?k=forged")).StatusCode);

        // Changing the text removes the audio and its files.
        sections[0] = sections[0] with { text = "Yeni metin." };
        var changed = (await (await admin.PutAsync(path, new { title = version.Title, language = version.Language, sections, confirmed = true }))
            .Content.ReadFromJsonAsync<VersionDto>(Json))!;
        Assert.Equal("none", changed.AudioStatus);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{path}/audio/0")).StatusCode);
        Assert.False(Directory.Exists(Path.Combine(app.StoragePath, "audio-versions", project.ToString("N"), version.Id.ToString("N"))));
    }

    [Fact]
    public async Task A_failing_engine_leaves_the_version_without_audio_and_says_why()
    {
        piper.Fail = true;
        var project = await ProjectAsync();
        var version = (await (await admin.PostAsync($"/api/projects/{project}/audio-versions/text",
            new { text = "One sentence.", language = "en" })).Content.ReadFromJsonAsync<VersionDto>(Json))!;
        var path = $"/api/projects/{project}/audio-versions/{version.Id}";
        await admin.PostAsync($"{path}/audio", new { });
        version = await WaitForAudioAsync(path);
        Assert.Equal(("failed", "The speech engine answered 500 Internal Server Error."), (version.AudioStatus, version.AudioError));
    }

    [Fact]
    public async Task Without_an_engine_no_audio_is_made_and_the_page_reads_with_the_browser()
    {
        await using var plain = new EqlioApp(postgres.NewDatabase());
        var client = await plain.AdminClientAsync();
        var created = await client.PostAsync("/api/projects", new { name = "Site", baseUrl = "https://example.com/" });
        var project = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var version = (await (await client.PostAsync($"/api/projects/{project}/audio-versions/text", new { text = "Hello.", language = "en" }))
            .Content.ReadFromJsonAsync<VersionDto>(Json))!;

        var list = await client.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audio-versions", Json);
        Assert.False(list.GetProperty("speech").GetProperty("configured").GetBoolean());
        var refused = await client.PostAsync($"/api/projects/{project}/audio-versions/{version.Id}/audio", new { });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("notConfigured", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var page = await (await client.Http.GetAsync(version.PagePath)).Content.ReadAsStringAsync();
        Assert.Contains("\"audio\":null", page, StringComparison.Ordinal);
        Assert.Contains("Read aloud by your browser", page, StringComparison.Ordinal);
    }

    private async Task<VersionDto> WaitForAudioAsync(string path)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var version = (await admin.Http.GetFromJsonAsync<VersionDto>(path, Json))!;
            if (version.AudioStatus is not "pending")
            {
                return version;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException("The audio was not made.");
    }

    private static async Task AssertRefusedAsync(HttpResponseMessage response, string code)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private async Task<Guid> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> UploadAsync(Guid project, byte[] content, string name, string? language = "en")
    {
        var form = new MultipartFormDataContent();
        if (language is not null)
        {
            form.Add(new StringContent(language), "language");
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", name);
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project}/audio-versions") { Content = form };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    [GeneratedRegex("\"suffix\":\"(?<suffix>[^\"]*)\"")]
    private static partial Regex SuffixPattern();

    private sealed record SectionDto(string? Heading, int Level, string Text);

    private sealed record VersionDto(
        Guid Id, string Title, string Language, string Source, string? FileName, List<SectionDto> Sections, bool Confirmed, int Units,
        string AudioStatus, string? AudioVoice, string? AudioError, string PagePath);

    /// <summary>Answers like Piper's HTTP server: a small WAV file for each sentence, and records what it was asked.</summary>
    private sealed class FakePiper : HttpMessageHandler
    {
        public ConcurrentQueue<string> Requests { get; } = new();

        public bool Fail { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("http://piper.test:5000/synthesize", request.RequestUri!.ToString());
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            Requests.Enqueue($"{body.GetProperty("text").GetString()}|{body.GetProperty("voice").GetString()}");
            if (Fail)
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            byte[] wav = [.. "RIFF"u8.ToArray(), 36, 0, 0, 0, .. "WAVEfmt "u8.ToArray(), .. new byte[32]];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(wav) { Headers = { ContentType = new MediaTypeHeaderValue("audio/wav") } } };
        }
    }
}
