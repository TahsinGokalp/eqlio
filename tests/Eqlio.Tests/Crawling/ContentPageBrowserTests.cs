using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Documents.ContentPages;
using Microsoft.Playwright;
using Xunit.Abstractions;
using ZXing;
using ZXing.Common;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// The pages a content page's QR code opens, in a real browser: axe-core in every interface language, light and
/// dark, at a phone's width and at 320 CSS pixels without sideways scrolling, a visible focus, the title and the
/// choices first, and no request but the page itself. And the QR code's SVG drawn by the browser, as the interface
/// makes its PNG, read back by a QR reader with its frame and text.
/// </summary>
public sealed class ContentPageBrowserTests(ITestOutputHelper output) : IAsyncLifetime
{
    private const string Origin = "https://access.example.org";

    private IPlaywright playwright = null!;
    private IBrowser browser = null!;

    public async Task InitializeAsync()
    {
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    public async Task DisposeAsync()
    {
        await browser.DisposeAsync();
        playwright.Dispose();
    }

    public static TheoryData<string> Languages => new(Eqlio.Core.Localization.InterfaceLanguages.All);

    private static ContentPage Sample(string language) => new()
    {
        Slug = "abcd2345",
        Title = "Mietvertrag für die Wohnung in der Hauptstraße 12, zweiter Stock links",
        Language = language,
        EasyReadText = "# Was im Vertrag steht\n\nSie mieten die Wohnung.\n\nSie zahlen jeden Monat.",
        FullText = "# Vertrag\n\nDie Miete ist am ersten Tag jedes Monats fällig.\n\n## Kündigung\n\nDrei Monate zum Monatsende.",
        LargePrint = true,
    };

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task The_pages_are_accessible_on_a_phone_in_each_language(string language)
    {
        var page = Sample(language);
        var video = new ContentPageVideo("Vertrag in DGS", "gsg", "A. Dolmetscherin", "Die Miete ist am ersten Tag fällig.", [("/sign-language/p/videos/v/720.mp4", "video/mp4")]);
        var pages = new (string Name, string Html)[]
        {
            ("choices", ContentPageHtml.Choices(page, [ContentAlternative.Audio, ContentAlternative.Sign, ContentAlternative.EasyRead, ContentAlternative.FullText, ContentAlternative.LargePrint], "gsg")),
            ("easy-read", ContentPageHtml.Text(page, ContentAlternative.EasyRead, page.EasyReadText!)),
            ("text", ContentPageHtml.Text(page, ContentAlternative.FullText, page.FullText!)),
            ("large-print", ContentPageHtml.Text(page, ContentAlternative.LargePrint, page.FullText!)),
            ("sign-language", ContentPageHtml.Sign(page, video)),
            ("not found", ContentPageHtml.NotFound(language)),
        };

        foreach (var (kind, html) in pages)
        {
            foreach (var dark in new[] { false, true })
            {
                var name = $"{language}, {kind}{(dark ? ", dark" : string.Empty)}";
                await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
                {
                    ColorScheme = dark ? ColorScheme.Dark : ColorScheme.Light,
                    ViewportSize = new ViewportSize { Width = 390, Height = 844 },
                    IsMobile = true,
                    HasTouch = true,
                });
                var tab = await context.NewPageAsync();
                var requests = new List<string>();
                tab.Request += (_, request) => requests.Add(request.Url);
                await tab.RouteAsync("**/*", route => route.Request.Url == Origin + "/c/abcd2345"
                    ? route.FulfillAsync(new RouteFulfillOptions
                    {
                        Status = 200,
                        ContentType = "text/html; charset=utf-8",
                        Body = html,
                        Headers = new Dictionary<string, string> { ["Content-Security-Policy"] = ContentPageHtml.ContentSecurityPolicy },
                    })
                    : route.FulfillAsync(new RouteFulfillOptions { Status = 404 }));
                await tab.GotoAsync(Origin + "/c/abcd2345");

                var result = await tab.RunAxe(new AxeRunOptions
                {
                    RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] },
                });
                foreach (var violation in result.Violations)
                {
                    output.WriteLine($"{name}: {violation.Id}: {string.Join(", ", violation.Nodes.Select(n => n.Target?.ToString()))}");
                }

                Assert.Empty(result.Violations);

                // Nothing but the page, and on the sign-language page its video, which is on the same site.
                Assert.All(requests, url => Assert.StartsWith(Origin + "/", url, StringComparison.Ordinal));
                Assert.Equal(kind == "sign-language" ? 2 : 1, requests.Count);

                if (kind == "choices")
                {
                    // A screen reader meets the title first, then the choices.
                    var order = await tab.EvaluateAsync<string[]>("() => Array.from(document.querySelector('main').children).map(e => e.tagName)");
                    Assert.Equal(["H1", "NAV"], order);
                    Assert.Equal(5, await tab.Locator("nav li a").CountAsync());
                    var height = await tab.Locator("nav li a").First.EvaluateAsync<double>("e => e.getBoundingClientRect().height");
                    Assert.True(height >= 44, $"{name}: a choice is {height} px high.");
                }

                if (kind != "not found")
                {
                    var link = tab.Locator(kind == "choices" ? "nav a" : "a").First;
                    await link.FocusAsync();
                    var outline = await link.EvaluateAsync<string>("e => getComputedStyle(e).outlineStyle + ' ' + getComputedStyle(e).outlineWidth");
                    Assert.True(outline.StartsWith("solid", StringComparison.Ordinal) && !outline.EndsWith(" 0px", StringComparison.Ordinal), $"{name}: no focus outline ({outline})");
                }

                await tab.SetViewportSizeAsync(320, 640);
                var overflow = await tab.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
                Assert.True(overflow <= 0, $"{name} scrolls sideways by {overflow} px at 320 px.");
            }
        }
    }

    [Theory]
    [InlineData(QrErrorCorrection.L, false, null, false)]
    [InlineData(QrErrorCorrection.Q, true, "Sesli ve işaret dilli sürüm", true)]
    [InlineData(QrErrorCorrection.H, true, "Hörfassung und Gebärdensprache für alle Seiten dieses Vertrags", true)]
    public async Task The_svg_drawn_by_the_browser_reads_back_as_the_address(QrErrorCorrection level, bool frame, string? caption, bool address)
    {
        foreach (var slug in new[] { "abcd2345", new string('k', ContentPage.LongSlugLength) })
        {
            var url = $"{Origin}/c/{slug}";
            var svg = QrCodeImage.Svg(url, new QrCodeStyle(level, frame, caption, address ? url["https://".Length..] : null));
            var tab = await browser.NewPageAsync();

            // As the interface makes the PNG for 30 mm: the SVG as an image, drawn on a canvas of whole pixels per module.
            var grey = await tab.EvaluateAsync<int[]>("""
                async (svg) => {
                  const image = new Image();
                  image.src = URL.createObjectURL(new Blob([svg], { type: 'image/svg+xml' }));
                  await image.decode();
                  const modules = Number(/viewBox="0 0 ([\d.]+) /.exec(svg)[1]); const width = Math.max(2, Math.round(354 / modules)) * modules, height = Math.round(width * image.naturalHeight / image.naturalWidth);
                  const canvas = document.createElement('canvas');
                  canvas.width = width; canvas.height = height;
                  const context = canvas.getContext('2d');
                  context.imageSmoothingEnabled = false;
                  context.fillStyle = '#fff'; context.fillRect(0, 0, width, height);
                  context.drawImage(image, 0, 0, width, height);
                  const data = context.getImageData(0, 0, width, height).data;
                  const grey = [width, height];
                  for (let i = 0; i < data.length; i += 4) grey.push(data[i]);
                  return grey;
                }
                """, svg);
            await tab.CloseAsync();

            var (width, height) = (grey[0], grey[1]);
            var modules = QrCodeImage.Modules(url, level).Length + 2 * QrCodeImage.QuietZone;
            Assert.Equal(0, width % modules);
            var pixels = grey.Skip(2).Select(v => (byte)v).ToArray();

            // The square of the code, which a phone's camera frames; the lines of text are under it.
            var square = pixels[..(width * width)];
            var read = Read(square, width) ?? Read(Sampled(square, width, width / modules), 2 * modules);
            Assert.Equal(url, read);
            Assert.True(caption is null && !address ? height == width : height > width, $"{width}×{height}");
        }
    }

    private static string? Read(byte[] pixels, int side) =>
        new MultiFormatReader().decode(
            new BinaryBitmap(new HybridBinarizer(new RGBLuminanceSource(pixels, side, side, RGBLuminanceSource.BitmapFormat.Gray8))),
            new Dictionary<DecodeHintType, object>
            {
                [DecodeHintType.POSSIBLE_FORMATS] = new List<BarcodeFormat> { BarcodeFormat.QR_CODE },
                [DecodeHintType.TRY_HARDER] = true,
            })?.Text;

    /// <summary>
    /// The drawn pixels sampled at each module's centre, two pixels a module. The reader of the tests misses some
    /// codes drawn large (version 5 at level Q) that other readers find in the same pixels, but reads them at this size.
    /// </summary>
    private static byte[] Sampled(byte[] pixels, int side, int scale)
    {
        var modules = side / scale;
        var result = new byte[modules * 2 * modules * 2];
        for (var y = 0; y < modules * 2; y++)
        {
            for (var x = 0; x < modules * 2; x++)
            {
                result[y * modules * 2 + x] = pixels[((y / 2) * scale + scale / 2) * side + (x / 2) * scale + scale / 2];
            }
        }

        return result;
    }
}
