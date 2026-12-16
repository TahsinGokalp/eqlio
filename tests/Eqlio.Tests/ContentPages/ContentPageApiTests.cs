using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Api.Accounts;
using Eqlio.Core.Documents.ContentPages;
using Eqlio.Tests.Accounts;
using Eqlio.Tests.SignLanguage;
using ZXing;
using ZXing.Common;

namespace Eqlio.Tests.ContentPages;

/// <summary>
/// Accessible content pages through the API: made with their alternatives, given a QR code as SVG and PNG that a
/// reader decodes to the short address, changed without the address or code changing, and opened by visitors without
/// a session, a cookie or anything from another site.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed partial class ContentPageApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string BaseUrl = "https://access.example.org";

    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["ContentPages:BaseUrl"] = BaseUrl + "/" });
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task A_page_gets_a_short_address_and_a_qr_code_in_svg_and_png_that_reads_back_as_that_address()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/content-pages", new
        {
            title = "Bus timetable",
            language = "en",
            easyReadText = "# When buses run\n\nBuses run every day.",
            fullText = "# Timetable\n\nLine 4 runs every ten minutes from 6 to 22.",
            largePrint = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var page = (await created.Content.ReadFromJsonAsync<PageDto>(Json))!;
        Assert.Matches("^[23456789abcdefghjkmnpqrstuvwxyz]{8}$", page.Slug);
        Assert.Equal($"{BaseUrl}/c/{page.Slug}", page.Address);
        Assert.Equal(["easyRead", "fullText", "largePrint"], page.Alternatives);
        Assert.False(page.Indexable);

        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/content-pages", Json);
        Assert.Equal((BaseUrl, "contentPages"), (list.GetProperty("baseUrl").GetString(), list.GetProperty("baseSource").GetString()));
        Assert.Equal(1, list.GetProperty("items").GetArrayLength());

        var svg = await admin.Http.GetAsync($"/api/projects/{project}/content-pages/{page.Id}/qr?format=svg&level=H&frame=true&caption=Audio%20and%20sign-language%20version&address=true");
        Assert.Equal(HttpStatusCode.OK, svg.StatusCode);
        Assert.Equal("image/svg+xml", svg.Content.Headers.ContentType!.MediaType);
        Assert.Equal($"qr-{page.Slug}.svg", svg.Content.Headers.ContentDisposition!.FileName);
        var svgText = await svg.Content.ReadAsStringAsync();
        Assert.StartsWith("<svg xmlns=\"http://www.w3.org/2000/svg\"", svgText, StringComparison.Ordinal);
        Assert.Contains(">sign-language version</text>", svgText, StringComparison.Ordinal);
        Assert.Contains($">access.example.org/c/{page.Slug}</text>", svgText, StringComparison.Ordinal);
        Assert.Contains("stroke=\"#000000\"", svgText, StringComparison.Ordinal);

        var png = await admin.Http.GetAsync($"/api/projects/{project}/content-pages/{page.Id}/qr?format=png&size=1200&level=Q");
        Assert.Equal(HttpStatusCode.OK, png.StatusCode);
        Assert.Equal("image/png", png.Content.Headers.ContentType!.MediaType);
        var pngBytes = await png.Content.ReadAsByteArrayAsync();
        var (width, height) = PngSize(pngBytes);
        Assert.Equal(width, height);
        Assert.InRange(width, 1000, 1200);
        Assert.Equal(page.Address, Decode(pngBytes));

        // The modules of the SVG are the same code.
        Assert.Equal(page.Address, ReadSvg(svgText));

        var wrong = await admin.Http.GetAsync($"/api/projects/{project}/content-pages/{page.Id}/qr?format=gif&level=X&size=10&caption={new string('a', 61)}");
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        var errors = (await wrong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal(["caption", "format", "level", "size"], errors.EnumerateObject().Select(e => e.Name).Order());
    }

    [Fact]
    public async Task Changing_what_a_page_offers_keeps_its_address_and_code()
    {
        var project = await ProjectAsync();
        var page = await CreateAsync(project, new { title = "Leaflet", language = "tr", fullText = "İlk metin." });
        var qr = $"/api/projects/{project}/content-pages/{page.Id}/qr?format=png&size=600";
        var before = await admin.Http.GetByteArrayAsync(qr);
        var beforeSvg = await admin.Http.GetStringAsync(qr.Replace("png", "svg", StringComparison.Ordinal));

        var video = await VideoAsync(project);
        var changed = await admin.PutAsync($"/api/projects/{project}/content-pages/{page.Id}", new
        {
            title = "Leaflet, second edition",
            language = "tr",
            signLanguageVideoId = video,
            easyReadText = "Kolay metin.",
            fullText = "Yeni metin.",
            largePrint = true,
            indexable = true,
            slug = "changed1",
        });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var after = (await changed.Content.ReadFromJsonAsync<PageDto>(Json))!;
        Assert.Equal((page.Slug, page.Address), (after.Slug, after.Address));
        Assert.Equal(["signLanguage", "easyRead", "fullText", "largePrint"], after.Alternatives);
        Assert.Equal(before, await admin.Http.GetByteArrayAsync(qr));
        Assert.Equal(beforeSvg, await admin.Http.GetStringAsync(qr.Replace("png", "svg", StringComparison.Ordinal)));

        var visitor = app.CreateDefaultClient();
        var html = await visitor.GetStringAsync(page.Path);
        Assert.Contains("<h1>Leaflet, second edition</h1>", html, StringComparison.Ordinal);
        Assert.Contains("Yeni metin.", WebUtility.HtmlDecode(await visitor.GetStringAsync(page.Path + "/text")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Visitors_get_the_pages_without_a_cookie_a_script_or_anything_from_another_site_and_only_a_total_is_counted()
    {
        var project = await ProjectAsync();
        var video = await VideoAsync(project);
        var version = await ConfirmedAudioVersionAsync(project);
        var page = await CreateAsync(project, new
        {
            title = "Rental contract",
            language = "en",
            audioVersionId = version,
            signLanguageVideoId = video,
            easyReadText = "# What the contract says\n\nYou rent the flat.\n\nYou pay every month.",
            fullText = "# Contract\n\nThe tenant pays the rent on the first day of each month.",
            largePrint = true,
        });
        Assert.Equal(["audio", "signLanguage", "easyRead", "fullText", "largePrint"], page.Alternatives);

        // A client without a cookie handler, so that every Set-Cookie header would be seen.
        var visitor = app.CreateDefaultClient();
        foreach (var path in new[] { "", "/audio", "/sign-language", "/easy-read", "/text", "/large-print" })
        {
            var response = await visitor.GetAsync(page.Path + path);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}");
            Assert.False(response.Headers.Contains("Set-Cookie"), path);
            Assert.Equal("noindex, nofollow", response.Headers.GetValues("X-Robots-Tag").Single());
            Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
            var policy = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.StartsWith("default-src 'none';", policy, StringComparison.Ordinal);
            Assert.DoesNotContain("http", policy, StringComparison.Ordinal);

            // Nothing is loaded from or sent to another site: every address in the page is on this one.
            var html = await response.Content.ReadAsStringAsync();
            Assert.All(AddressAttribute().Matches(html), m => Assert.Matches("^(/|#)", m.Groups[1].Value));
            Assert.DoesNotContain("//", Regex.Replace(html, "<script[^>]*>[\\s\\S]*?</script>", string.Empty), StringComparison.Ordinal);
            if (path is not "/audio")
            {
                Assert.DoesNotContain("<script", html, StringComparison.Ordinal);
            }
        }

        var choices = await visitor.GetStringAsync(page.Path);
        var main = choices[choices.IndexOf("<main>", StringComparison.Ordinal)..];
        Assert.StartsWith("<main><h1>Rental contract</h1><nav aria-labelledby=\"choose\"><h2 id=\"choose\">Choose a version</h2>", main, StringComparison.Ordinal);
        Assert.Contains($"<a href=\"/c/{page.Slug}/sign-language\"><span class=\"name\">Sign language</span> <span class=\"hint\">Video in sign language (DGS) with its written text</span></a>", choices, StringComparison.Ordinal);
        var sign = await visitor.GetStringAsync(page.Path + "/sign-language");
        Assert.Contains($"<source src=\"/sign-language/{project}/videos/{video}/original.mp4\" type=\"video/mp4\">", sign, StringComparison.Ordinal);
        Assert.Contains("<body class=\"large\">", await visitor.GetStringAsync(page.Path + "/large-print"), StringComparison.Ordinal);

        // Seven opens of the first page (one above, one in the loop, one here and four more); the others do not count.
        await visitor.GetStringAsync(page.Path);
        for (var i = 0; i < 4; i++)
        {
            await visitor.GetAsync(page.Path);
        }

        await visitor.SendAsync(new HttpRequestMessage(HttpMethod.Head, page.Path));
        var counted = await admin.Http.GetFromJsonAsync<PageDto>($"/api/projects/{project}/content-pages/{page.Id}", Json);
        Assert.Equal(7, counted!.OpenCount);

        // An unconfirmed audio version is not offered.
        var audioVersion = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audio-versions/{version}", Json);
        await admin.PutAsync($"/api/projects/{project}/audio-versions/{version}", new
        {
            title = audioVersion.GetProperty("title").GetString(),
            language = "en",
            sections = audioVersion.GetProperty("sections"),
            confirmed = false,
        });
        Assert.DoesNotContain("/audio\"", await visitor.GetStringAsync(page.Path), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(page.Path + "/audio")).StatusCode);
    }

    [Fact]
    public async Task Unknown_or_deleted_addresses_say_not_found_and_an_unguessable_address_is_long()
    {
        var project = await ProjectAsync();
        var page = await CreateAsync(project, new { title = "Poster", language = "de", fullText = "Text.", indexable = true, unguessable = true });
        Assert.Matches("^[23456789abcdefghjkmnpqrstuvwxyz]{26}$", page.Slug);

        var visitor = app.CreateDefaultClient();
        var opened = await visitor.GetAsync(page.Path);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        Assert.False(opened.Headers.Contains("X-Robots-Tag"));
        var html = await opened.Content.ReadAsStringAsync();
        Assert.Contains("<html lang=\"de\">", html, StringComparison.Ordinal);
        Assert.Contains("Fassung wählen", WebUtility.HtmlDecode(html), StringComparison.Ordinal);
        Assert.DoesNotContain("name=\"robots\"", html, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/content-pages/{page.Id}")).StatusCode);
        var request = new HttpRequestMessage(HttpMethod.Get, page.Path);
        request.Headers.AcceptLanguage.ParseAdd("tr-TR");
        var gone = await visitor.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Contains("Sayfa bulunamadı", WebUtility.HtmlDecode(await gone.Content.ReadAsStringAsync()), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/c/notaslug")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(page.Path + "/nothing")).StatusCode);
    }

    [Fact]
    public async Task A_page_needs_a_title_a_language_and_one_version_of_this_project()
    {
        var project = await ProjectAsync();
        var other = await ProjectAsync();
        var foreignVideo = await VideoAsync(other);
        var empty = await admin.PostAsync($"/api/projects/{project}/content-pages", new { title = " ", language = "not a tag", largePrint = true, signLanguageVideoId = foreignVideo });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        var errors = (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal(["language", "largePrint", "signLanguageVideoId", "title"], errors.EnumerateObject().Select(e => e.Name).Order());

        var nothing = await admin.PostAsync($"/api/projects/{project}/content-pages", new { title = "Nothing", language = "en" });
        Assert.Equal(
            ["alternatives"],
            (await nothing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject().Select(e => e.Name));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{other}/content-pages/{Guid.NewGuid()}")).StatusCode);
    }

    private async Task<PageDto> CreateAsync(Guid project, object body)
    {
        var created = await admin.PostAsync($"/api/projects/{project}/content-pages", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<PageDto>(Json))!;
    }

    private async Task<Guid> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> ConfirmedAudioVersionAsync(Guid project)
    {
        var created = await admin.PostAsync($"/api/projects/{project}/audio-versions/text",
            new { text = "# Contract\n\nThe tenant pays the rent.", format = "markdown", language = "en", title = "Contract" });
        var version = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = version.GetProperty("id").GetGuid();
        var confirmed = await admin.PutAsync($"/api/projects/{project}/audio-versions/{id}",
            new { title = "Contract", language = "en", sections = version.GetProperty("sections"), confirmed = true });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        return id;
    }

    private async Task<Guid> VideoAsync(Guid project)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Contract in DGS"), "title" },
            { new StringContent("gsg"), "language" },
            { new StringContent("The tenant pays the rent."), "transcript" },
        };
        var file = new ByteArrayContent(SampleVideos.Mp4(5));
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        form.Add(file, "file", "contract.mp4");
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{project}/sign-language") { Content = form };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        var response = await admin.Http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static (int Width, int Height) PngSize(byte[] png) =>
        (System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));

    /// <summary>The text a QR reader finds in an 8-bit greyscale PNG without filters, as <see cref="QrCodeImage"/> writes them.</summary>
    private static string? Decode(byte[] png)
    {
        var (width, height) = PngSize(png);
        using var compressed = new MemoryStream();
        var position = 8;
        while (position < png.Length)
        {
            var length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(position));
            var type = System.Text.Encoding.ASCII.GetString(png, position + 4, 4);
            if (type == "IDAT")
            {
                compressed.Write(png, position + 8, length);
            }

            position += 12 + length;
        }

        compressed.Position = 0;
        using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        zlib.CopyTo(raw);
        var rows = raw.ToArray();
        var pixels = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            Assert.Equal(0, rows[y * (width + 1)]);
            Array.Copy(rows, y * (width + 1) + 1, pixels, y * width, width);
        }

        return Read(pixels, width, height);
    }

    /// <summary>The SVG's module rectangles drawn at four pixels a module, read back.</summary>
    private static string? ReadSvg(string svg)
    {
        var viewBox = Regex.Match(svg, "viewBox=\"0 0 (\\d+) ").Groups[1].Value;
        var modules = int.Parse(viewBox, System.Globalization.CultureInfo.InvariantCulture);
        const int scale = 4;
        var side = modules * scale;
        var pixels = new byte[side * side];
        Array.Fill(pixels, (byte)0xFF);
        foreach (Match run in Regex.Matches(svg, "M(\\d+) (\\d+)h(\\d+)v1h-\\d+z"))
        {
            var (x, y, length) = (int.Parse(run.Groups[1].Value), int.Parse(run.Groups[2].Value), int.Parse(run.Groups[3].Value));
            for (var py = 0; py < scale; py++)
            {
                Array.Fill(pixels, (byte)0, (y * scale + py) * side + x * scale, length * scale);
            }
        }

        return Read(pixels, side, side);
    }

    private static string? Read(byte[] pixels, int width, int height)
    {
        var source = new RGBLuminanceSource(pixels, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
        var result = new MultiFormatReader().decode(
            new BinaryBitmap(new HybridBinarizer(source)),
            new Dictionary<DecodeHintType, object> { [DecodeHintType.POSSIBLE_FORMATS] = new List<BarcodeFormat> { BarcodeFormat.QR_CODE } });
        return result?.Text;
    }

    [GeneratedRegex("(?:href|src)=\"([^\"]*)\"")]
    private static partial Regex AddressAttribute();

    private sealed record PageDto(
        Guid Id, string Slug, string Path, string? Address, string Title, string Language, bool Indexable, List<string> Alternatives, long OpenCount);
}
