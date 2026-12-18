using System.Buffers.Binary;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Documents.AudioVersions;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// The listening page of an audio version in a real browser: axe-core in every interface language, light and dark,
/// reflow at 320 CSS pixels and a visible focus; reading a sentence at a time with the keyboard (speech synthesis is
/// replaced by a recorder, as a headless browser has no voices); the server-made audio played file by file; and PDFs
/// printed by the browser, with running headers and page numbers, split by their headings.
/// </summary>
public sealed class ListeningPageTests(ITestOutputHelper output) : IAsyncLifetime
{
    private const string Address = "https://eqlio.example.org/listen";

    /// <summary>Records what the page asks the speech synthesis to say, and ends each sentence after a moment.</summary>
    private const string SpeechRecorder = """
        (() => {
          window.__spoken = [];
          let timer = null, current = null;
          const synth = {
            speak(u) { window.__spoken.push({ text: u.text, rate: u.rate, lang: u.lang, voice: u.voice ? u.voice.name : null }); current = u; timer = setTimeout(() => { current = null; u.onend && u.onend({}); }, 60); },
            cancel() { clearTimeout(timer); const u = current; current = null; if (u && u.onerror) u.onerror({ error: 'interrupted' }); },
            pause() {}, resume() {},
            getVoices() { return [{ name: 'Test voice', lang: 'en-GB', voiceURI: 'test-en' }, { name: 'Andere', lang: 'de-DE', voiceURI: 'test-de' }]; },
            addEventListener() {}, removeEventListener() {},
          };
          Object.defineProperty(window, 'speechSynthesis', { value: synth, configurable: true });
          window.SpeechSynthesisUtterance = function (text) { this.text = text; };
        })();
        """;

    private IPlaywright playwright = null!;
    private IBrowser browser = null!;

    public async Task InitializeAsync()
    {
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = ["--autoplay-policy=no-user-gesture-required"],
        });
    }

    public async Task DisposeAsync()
    {
        await browser.DisposeAsync();
        playwright.Dispose();
    }

    public static TheoryData<string> Languages => new(Eqlio.Core.Localization.InterfaceLanguages.All);

    private static AudioVersion Sample(string language = "en", bool confirmed = true) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Title = "Annual report",
        Language = language,
        Confirmed = confirmed,
        Sections =
        [
            new AudioSection(null, 1, "Welcome. This is the start."),
            new AudioSection("Services", 1, "We lend books. Visit us."),
            new AudioSection("Contact", 2, "Write to us."),
        ],
    };

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task The_listening_page_is_accessible_in_each_language(string language)
    {
        foreach (var (confirmed, audio) in new (bool, ListeningAudio)[] { (true, new ListeningAudio.Browser()), (false, new ListeningAudio.Files("/audio/", null, "tr_TR-dfki-medium")) })
        {
            var html = ListeningPage.Render(Sample(language, confirmed), audio);
            foreach (var dark in new[] { false, true })
            {
                var name = $"{language}{(confirmed ? string.Empty : ", unconfirmed, server audio")}{(dark ? ", dark" : string.Empty)}";
                await using var context = await browser.NewContextAsync(new BrowserNewContextOptions { ColorScheme = dark ? ColorScheme.Dark : ColorScheme.Light });
                var page = await context.NewPageAsync();
                await page.AddInitScriptAsync(SpeechRecorder);
                var requests = new List<string>();
                page.Request += (_, request) => requests.Add(request.Url);
                await ServeAsync(page, html);
                await page.GotoAsync(Address);

                Assert.Equal(language, await page.GetAttributeAsync("html", "lang"));
                Assert.Equal(language, await page.GetAttributeAsync("main", "lang"));
                Assert.False(await page.Locator("#play").IsDisabledAsync(), name);
                var result = await page.RunAxe(new AxeRunOptions
                {
                    RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] },
                });
                foreach (var violation in result.Violations)
                {
                    output.WriteLine($"{name}: {violation.Id}: {string.Join(", ", violation.Nodes.Select(n => n.Target?.ToString()))}");
                }

                Assert.Empty(result.Violations);
                Assert.Equal([Address], requests);

                foreach (var selector in new[] { "#play", "#rate", "nav a" })
                {
                    await page.Locator(selector).First.FocusAsync();
                    var outline = await page.Locator(selector).First.EvaluateAsync<string>("e => getComputedStyle(e).outlineStyle + ' ' + getComputedStyle(e).outlineWidth");
                    Assert.True(outline.StartsWith("solid", StringComparison.Ordinal) && !outline.EndsWith(" 0px", StringComparison.Ordinal), $"{name}: no focus outline on {selector} ({outline})");
                }

                await page.SetViewportSizeAsync(320, 640);
                var overflow = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
                Assert.True(overflow <= 0, $"{name} scrolls sideways by {overflow} px at 320 px.");
            }
        }
    }

    [Fact]
    public async Task The_player_reads_a_sentence_at_a_time_and_is_used_with_the_keyboard_alone()
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync(SpeechRecorder);
        await ServeAsync(page, ListeningPage.Render(Sample(), new ListeningAudio.Browser()));
        await page.GotoAsync(Address);

        // The skip link comes first, then the player's buttons in order.
        var order = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            order.Add(await page.EvaluateAsync<string>("() => document.activeElement.id || document.activeElement.textContent"));
        }

        Assert.Equal(["Skip to the text", "previous-section", "previous", "play"], order);
        Assert.True(await page.Locator("#voice-field").IsVisibleAsync());
        Assert.Equal(["", "test-en"], await page.Locator("#voice option").EvaluateAllAsync<string[]>("o => o.map(x => x.value)"));

        await page.Keyboard.PressAsync("Enter");
        Assert.Equal("Pause", await page.Locator("#play").TextContentAsync());
        await page.WaitForFunctionAsync("() => window.__spoken.length >= 3");
        var spoken = await page.EvaluateAsync<string[]>("() => window.__spoken.map(s => s.text)");
        Assert.Equal(["Welcome.", "This is the start.", "Services"], spoken[..3]);
        Assert.Equal("en", await page.EvaluateAsync<string>("() => window.__spoken[0].lang"));
        // The heading of the second section is highlighted while it is read, and its section is announced.
        await page.WaitForFunctionAsync("() => document.querySelector('.unit.current')?.dataset.section === '1'");
        Assert.Equal("Section 2 of 3: Services", await page.Locator("#status").TextContentAsync());
        Assert.Equal(1, await page.Locator(".unit.current").CountAsync());

        // Pause with the keyboard, then jump to the next section and go on from there.
        await page.Keyboard.PressAsync("Space");
        Assert.Equal("Paused.", await page.Locator("#status").TextContentAsync());
        Assert.Equal("Play", await page.Locator("#play").TextContentAsync());
        var count = await page.EvaluateAsync<int>("() => window.__spoken.length");
        await page.WaitForTimeoutAsync(200);
        Assert.Equal(count, await page.EvaluateAsync<int>("() => window.__spoken.length"));

        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Tab");
        Assert.Equal("next-section", await page.EvaluateAsync<string>("() => document.activeElement.id"));
        await page.Keyboard.PressAsync("Enter");
        Assert.Equal("Section 3 of 3: Contact", await page.Locator("#status").TextContentAsync());
        Assert.Equal("Contact", await page.Locator(".unit.current").TextContentAsync());

        // A slower speed, then reading to the end.
        await page.Locator("#rate").SelectOptionAsync("0.75");
        await page.Locator("#play").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForFunctionAsync("() => document.getElementById('status').textContent === 'End of the document.'");
        var tail = await page.EvaluateAsync<double[]>("() => window.__spoken.slice(-2).map(s => s.rate)");
        Assert.Equal([0.75, 0.75], tail);
        Assert.Equal(["Contact", "Write to us."], (await page.EvaluateAsync<string[]>("() => window.__spoken.map(s => s.text)"))[^2..]);
        Assert.Equal("Play", await page.Locator("#play").TextContentAsync());

        // A link of the list of sections moves the focus to its section and reads on from it.
        await page.Locator("nav a", new PageLocatorOptions { HasText = "Services" }).FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        Assert.Equal("section-2", await page.EvaluateAsync<string>("() => document.activeElement.id"));
        Assert.Equal("Services", await page.Locator(".unit.current").TextContentAsync());
    }

    [Fact]
    public async Task The_server_made_audio_is_played_one_file_per_sentence()
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var played = new List<string>();
        await page.RouteAsync("**/*", async route =>
        {
            var url = route.Request.Url;
            if (url.Contains("/audio/", StringComparison.Ordinal))
            {
                played.Add(url[(url.LastIndexOf('/') + 1)..]);
                await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "audio/wav", BodyBytes = Silence() });
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "text/html; charset=utf-8",
                Body = ListeningPage.Render(Sample(), new ListeningAudio.Files("/audio/", "?k=token", "en_GB-alba-medium")),
                Headers = new Dictionary<string, string> { ["Content-Security-Policy"] = ListeningPage.ContentSecurityPolicy },
            });
        });
        await page.GotoAsync(Address);
        Assert.Contains("en_GB-alba-medium", await page.Locator("#source").TextContentAsync(), StringComparison.Ordinal);
        Assert.Equal(0, await page.Locator("#voice").CountAsync());

        await page.Locator("#play").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForFunctionAsync("() => document.getElementById('status').textContent === 'End of the document.'", null, new PageWaitForFunctionOptions { Timeout = 20_000 });
        Assert.Equal(["0?k=token", "1?k=token", "2?k=token", "3?k=token", "4?k=token", "5?k=token", "6?k=token"], played.Distinct().ToList());
    }

    [Fact]
    public async Task Without_speech_synthesis_or_audio_the_page_says_so_and_keeps_the_whole_text()
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync("delete window.speechSynthesis; delete window.SpeechSynthesisUtterance;");
        await ServeAsync(page, ListeningPage.Render(Sample(confirmed: false), new ListeningAudio.Browser()));
        await page.GotoAsync(Address);
        Assert.True(await page.Locator("#unsupported").IsVisibleAsync());
        Assert.True(await page.Locator("#play").IsDisabledAsync());
        Assert.True(await page.Locator("[data-testid=unconfirmed]").IsVisibleAsync());
        Assert.Equal(7, await page.Locator(".unit").CountAsync());
    }

    public static TheoryData<string, string[], string> PrintedPdfs => new()
    {
        {
            "tr",
            ["Yıllık rapor 2026", "Hizmetlerimiz", "Ödünç alma", "İletişim"],
            "Kütüphanemiz bu yıl iki yeni okuma salonu açtı. Ziyaretçiler kitapları dört hafta ödünç alabilir."
        },
        {
            "en",
            ["Annual report 2026", "Our services", "Borrowing", "Contact"],
            "Our library opened two new reading rooms this year. Visitors can borrow books for four weeks."
        },
        {
            "de",
            ["Jahresbericht 2026", "Unsere Angebote", "Ausleihe", "Kontakt"],
            "Unsere Bibliothek hat in diesem Jahr zwei neue Lesesäle eröffnet. Besucherinnen und Besucher können Bücher vier Wochen ausleihen."
        },
    };

    [Theory]
    [MemberData(nameof(PrintedPdfs))]
    public async Task A_pdf_printed_by_a_browser_with_running_headers_is_split_by_its_headings(string language, string[] headings, string first)
    {
        var filler = string.Join(" ", Enumerable.Repeat(first, 12));
        var html = $$"""
            <!doctype html><html lang="{{language}}"><head><meta charset="utf-8"><title>{{headings[0]}}</title>
            <style>body{font:12pt/1.5 sans-serif} h1{font-size:24pt} h2{font-size:17pt} h3{font-size:14pt}</style></head>
            <body><h1>{{headings[0]}}</h1><p>{{first}}</p>
            <h2>{{headings[1]}}</h2><p>{{filler}}</p><p>{{filler}}</p>
            <h3>{{headings[2]}}</h3><p>{{filler}}</p><p>{{filler}}</p>
            <h2>{{headings[3]}}</h2><p>{{first}}</p></body></html>
            """;
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(html);
        var pdf = await page.PdfAsync(new PagePdfOptions
        {
            Format = "A4",
            DisplayHeaderFooter = true,
            HeaderTemplate = $"<div style=\"font-size:9px;width:100%;text-align:center\">{headings[0]} – City Library</div>",
            FooterTemplate = "<div style=\"font-size:9px;width:100%;text-align:center\"><span class=\"pageNumber\"></span> / <span class=\"totalPages\"></span></div>",
            Margin = new Margin { Top = "25mm", Bottom = "25mm", Left = "20mm", Right = "20mm" },
            Tagged = true,
        });

        var result = DocumentText.FromPdf(pdf);
        Assert.Null(result.Problem);
        Assert.Equal(headings, result.Sections.Select(s => s.Heading));
        Assert.Equal([1, 2, 3, 2], result.Sections.Select(s => s.Level));
        Assert.Equal(first, result.Sections[0].Text);
        var all = string.Join("\n", result.Sections.Select(s => s.Text));
        Assert.DoesNotContain("City Library", all, StringComparison.Ordinal);
        Assert.DoesNotContain(" / ", all, StringComparison.Ordinal);
        Assert.True(Sentences.Of(result.Sections).Count > 10);
        output.WriteLine($"{language}: {result.Sections.Count} sections, {Sentences.Of(result.Sections).Count} reading units, {pdf.Length} bytes");
    }

    private static Task ServeAsync(IPage page, string html) =>
        page.RouteAsync("**/*", route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = 200,
            ContentType = "text/html; charset=utf-8",
            Body = html,
            Headers = new Dictionary<string, string> { ["Content-Security-Policy"] = ListeningPage.ContentSecurityPolicy },
        }));

    /// <summary>A tenth of a second of silence as a WAV file: 8 kHz, 16 bits, one channel.</summary>
    private static byte[] Silence()
    {
        const int samples = 800;
        var bytes = new byte[44 + samples * 2];
        "RIFF"u8.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 36 + samples * 2);
        "WAVEfmt "u8.CopyTo(bytes.AsSpan(8));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(20), 1);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(24), 8000);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28), 16000);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(32), 2);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(34), 16);
        "data"u8.CopyTo(bytes.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(40), samples * 2);
        return bytes;
    }
}
