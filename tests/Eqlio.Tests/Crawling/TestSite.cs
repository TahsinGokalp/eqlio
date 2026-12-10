using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// A small website with fixed HTML on the loopback interface. It has a robots.txt, a sitemap index, pages linking
/// to each other and to another site, a file, a download, a missing page and slow pages, and it records every
/// request it gets.
/// </summary>
public sealed partial class TestSite : IAsyncDisposable
{
    private readonly WebApplication _app;

    private TestSite(WebApplication app)
    {
        _app = app;
    }

    /// <summary>For example <c>http://127.0.0.1:41234</c>.</summary>
    public string Origin { get; private set; } = string.Empty;

    /// <summary>Paths with query strings, in the order they were requested.</summary>
    public ConcurrentQueue<string> Requests { get; } = new();

    public ConcurrentQueue<string> UserAgents { get; } = new();

    /// <summary>How long each <c>/slow/…</c> page takes to answer.</summary>
    public TimeSpan SlowDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Whether <c>/fixable</c> has its photo's text alternative.</summary>
    public bool PhotoFixed { get; set; }

    /// <summary>
    /// Whether the note on <c>/contrast</c> lost its background image: the engine cannot decide on its contrast over
    /// the image, and finds it failing on the plain background.
    /// </summary>
    public bool ContrastDecidable { get; set; }

    /// <summary>
    /// Which version <c>/changes</c> shows: the first has a photo without a text alternative, the second gives it one
    /// and adds an empty link. Both have an unnamed button.
    /// </summary>
    public bool ChangesSecondVersion { get; set; }

    /// <summary>Whether <c>/changes/form</c>, with a field without a label, answers with a server error.</summary>
    public bool ChangesFormDown { get; set; }

    public string Url(string path) => Origin + path;

    /// <summary>Forgets the requests so far; called before each test.</summary>
    public TestSite Reset()
    {
        Requests.Clear();
        UserAgents.Clear();
        SlowDelay = TimeSpan.FromSeconds(1);
        PhotoFixed = false;
        ContrastDecidable = false;
        ChangesSecondVersion = false;
        ChangesFormDown = false;
        ResetDocuments();
        return this;
    }

    public bool WasRequested(string pathPrefix) => Requests.Any(path => path.StartsWith(pathPrefix, StringComparison.Ordinal));

    public static async Task<TestSite> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        var app = builder.Build();
        var site = new TestSite(app);
        site.Map();
        await app.StartAsync();

        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        site.Origin = address.TrimEnd('/');
        return site;
    }

    private void Map()
    {
        MapKeyboardPages();
        MapLayoutPages();
        MapModePages();
        MapDocumentPages();
        MapMediaPages();
        MapLinkPages();

        _app.Use(async (context, next) =>
        {
            Requests.Enqueue(context.Request.Path + context.Request.QueryString);
            UserAgents.Enqueue(context.Request.Headers.UserAgent.ToString());
            await next(context);
        });

        _app.MapGet("/robots.txt", () => Results.Text($"""
            User-agent: *
            Disallow: /private/

            Sitemap: {Origin}/sitemap_index.xml
            """));

        _app.MapGet("/sitemap_index.xml", () => Results.Text($"""
            <?xml version="1.0" encoding="UTF-8"?>
            <sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
              <sitemap><loc>{Origin}/sitemap-pages.xml</loc></sitemap>
            </sitemapindex>
            """, "application/xml"));

        _app.MapGet("/sitemap-pages.xml", () =>
        {
            var urls = string.Concat(Enumerable.Range(1, 8).Select(i => $"<url><loc>{Origin}/s/{i}</loc></url>"));
            return Results.Text(
                $"""<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">{urls}<url><loc>{Origin}/private/listed</loc></url><url><loc>https://example.org/elsewhere</loc></url></urlset>""",
                "application/xml");
        });

        _app.MapGet("/", () => Page("Home", """
            <a href="/a">A</a> <a href="/a#section">A again</a> <a href="/a?utm_source=newsletter">A tracked</a>
            <a href="/b">B</a> <a href="c">C</a> <a href="/admin/panel">Admin</a> <a href="/private/secret">Secret</a>
            <a href="https://example.org/out">Elsewhere</a> <a href="/file.pdf">File</a> <a href="/download">Download</a>
            <a href="/missing">Missing</a> <a href="mailto:someone@example.org">Mail</a>
            """));
        _app.MapGet("/a", () => Page("A", """<img src="/pixel.png"> <a href="/a/deep">Deep</a>"""));
        _app.MapGet("/a/deep", () => Page("Deep", """<a href="/a/deeper">Deeper</a>"""));
        _app.MapGet("/a/deeper", () => Page("Deeper", "Bottom."));
        // Fails image-alt (1.1.1) and target-size (2.5.8, WCAG 2.2 only); the text on a gradient leaves contrast undecided.
        _app.MapGet("/rules", () => Page("Rules", """
            <img src="/pixel.png">
            <p><button style="width:10px;height:10px;padding:0;border:0;margin:0">x</button><button style="width:10px;height:10px;padding:0;border:0;margin:0">y</button></p>
            <p style="background-image:linear-gradient(#fff,#333);color:#777">Text on a gradient</p>
            """));
        // Grey text that meets the AA contrast ratio (4.5:1) but not AAA (7:1), and a named button of 30 × 30 pixels:
        // large enough for 2.5.8 (24 pixels), too small for 2.5.5 (44 pixels).
        _app.MapGet("/aaa", () => Page("Level AAA", """
            <p style="color:#767676;background:#fff">Grey text on white</p>
            <p><button type="button" aria-label="Close" style="width:30px;height:30px;padding:0;border:1px solid #000;margin:20px">x</button></p>
            """));
        // An image without a text alternative everywhere, an unnamed button only on narrow screens and an empty link
        // only on wide ones.
        _app.MapGet("/responsive", () => Page("Responsive", """
            <style>
              .narrow { display: none; }
              @media (max-width: 600px) { .narrow { display: block; } .wide { display: none; } }
            </style>
            <img src="/pixel.png">
            <nav class="narrow"><button></button> <a href="/m">Mobile menu</a></nav>
            <p class="wide"><a href="/b"></a></p>
            """));
        // A page whose server refuses phones.
        _app.MapGet("/desktop-only", (HttpContext context) => context.Request.Headers.UserAgent.ToString().Contains("Mobile")
            ? Results.StatusCode(503)
            : Page("Desktop only", """<img src="/pixel.png">"""));
        // Elements for screenshots: seven images of one rule, one far down, one fixed to the viewport, a hidden one.
        _app.MapGet("/evidence", () => Page("Evidence", $$"""
            <p>{{string.Concat(Enumerable.Range(1, 7).Select(i => $"<img src=\"/pixel.png\" width=\"40\" height=\"40\"> "))}}</p>
            <div style="height: 3000px">Tall content.</div>
            <button id="far"></button>
            <button id="fixed" style="position: fixed; bottom: 0; right: 0; width: 60px; height: 30px"></button>
            <div aria-hidden="true" style="opacity: 0"><a href="/b" id="invisible">B</a></div>
            """));

        // A page with the given number of failing elements, for measuring screenshot cost.
        _app.MapGet("/evidence/{count:int}", (int count) => Page("Evidence " + count, string.Concat(
            Enumerable.Range(1, count).Select(i => $"<p>Item {i} <img src=\"/pixel.png\" width=\"60\" height=\"30\"></p>"))));
        // Ten pages sharing a header and a footer. The header's logo and the footer's badge have no text
        // alternative on every page; each page also has its own photo without one. The header's id changes on every
        // load, its classes carry build hashes, and on even pages a banner comes first, which moves the logo down.
        _app.MapGet("/shared/{n:int}", (int n) =>
        {
            var nav = string.Concat(Enumerable.Range(1, 10).Select(i => $"""<a href="/shared/{i}">Page {i}</a> """));
            var banner = n % 2 == 0 ? $"""<p class="banner">Offer {n}</p>""" : string.Empty;
            return Results.Content(
                $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Shared {n}</title></head><body>""" +
                $"""<header id="header-{Guid.NewGuid():N}" class="site-header css-{n}f3a9">{banner}<a href="/shared/1" class="brand"><img src="/logo.png?v={n}" class="logo-{n}"></a><nav>{nav}</nav></header>""" +
                $"""<main><h1>Shared {n}</h1><p>Text of page {n}. <img src="/photos/{n}.png"></p></main>""" +
                """<footer><img src="/badge.png"></footer></body></html>""",
                "text/html; charset=utf-8");
        });
        _app.MapGet("/logo.png", Pixel);
        _app.MapGet("/badge.png", Pixel);
        _app.MapGet("/photos/{n:int}.png", (int n) => Pixel());
        // A photo without a text alternative until PhotoFixed, and a button without a name.
        _app.MapGet("/fixable", () => Page("Fixable", PhotoFixed
            ? """<img src="/pixel.png" alt="A photo"> <button></button>"""
            : """<img src="/pixel.png"> <button></button>"""));
        // Light grey text: over a background image (undecided), then on white (a failure); the element stays the same.
        _app.MapGet("/contrast", () => Page("Contrast", (ContrastDecidable
            ? "<style>.note { color: #aaa; background: #fff; }</style>"
            : "<style>.note { color: #aaa; background: #fff url(/pixel.png); }</style>") + "<p class=\"note\">A quiet note.</p>"));
        _app.MapGet("/changes", () => Page("Changes", (ChangesSecondVersion
            ? """<img src="/pixel.png" alt="A photo"> <a href="/changes"></a>"""
            : """<img src="/pixel.png">""") + """ <button></button> <a href="/changes/form">Form</a>"""));
        _app.MapGet("/changes/form", () => ChangesFormDown
            ? Results.Text("Down for maintenance", statusCode: 500)
            : Page("Form", """<input type="text">"""));
        // Contents for the guided tests: a skip link, images (one decorative, one in a link, one without alt, one
        // hidden), headings with a role heading, fields named in different ways, media and landmarks.
        _app.MapGet("/alt-images", () => Results.Content(
            """
            <!doctype html><html lang="de-DE"><head><meta charset="utf-8"><title>Alt images</title></head><body><main>
              <h1>Products</h1>
              <figure><img id="chart" src="/pixel.png" width="200" height="100"><figcaption>Sales by month</figcaption></figure>
              <p>Our new bicycle is red and light. <img id="photo" src="/pixel.png" alt="IMG_2041.jpg" width="120" height="80"></p>
              <a href="/b" id="home"><img id="logo" src="/pixel.png" width="60" height="30"> Back to the shop</a>
              <img id="tiny" src="/pixel.png" width="1" height="1">
              <section lang="fr"><p>Notre équipe à Lyon, au printemps.</p><img id="team" src="/pixel.png" width="50" height="50"></section>
            </main></body></html>
            """,
            "text/html; charset=utf-8"));
        // For the AI review: links that need their context, a link without a name, an image with an alternative to
        // judge next to ones the rules handle, a vague heading, a field label, a hard paragraph and navigation.
        _app.MapGet("/ai-review", () => Results.Content(
            """
            <!doctype html><html lang="en-GB"><head><meta charset="utf-8"><title>Opening hours</title></head><body>
            <header><nav aria-label="Main"><a href="/">Home</a></nav></header>
            <main>
              <h1>Welcome</h1>
              <p>Opening hours change in winter. <a id="more1" href="/hours">Read more</a></p>
              <p>Prices went up this year. <a id="more2" href="/prices">Read more</a></p>
              <a id="empty" href="/x"></a>
              <figure><img id="team" src="/pixel.png" alt="Logo" width="120" height="80"><figcaption>Our team</figcaption></figure>
              <img id="noalt" src="/pixel.png" width="50" height="50">
              <img id="deco" src="/pixel.png" alt="" width="50" height="50">
              <h2>Section 1</h2>
              <p>Pursuant to the aforementioned stipulations, visitors who have not previously registered are required to present identification upon arrival.</p>
              <form><label for="f1">Field 1</label><input id="f1"> <input id="nolabel"> <button>Send</button></form>
            </main></body></html>
            """,
            "text/html; charset=utf-8"));
        _app.MapGet("/contents", () => Results.Content(
            """
            <!doctype html><html lang="tr"><head><meta charset="utf-8"><title>Contents</title></head><body>
            <a href="#main">Skip to content</a>
            <header><nav aria-label="Main"><a href="/"><img src="/logo.png" alt="Home"></a></nav></header>
            <main id="main">
              <h1>Contents</h1>
              <img src="/pixel.png" alt="A red pixel">
              <img src="/pixel.png" alt="">
              <img src="/pixel.png" id="no-alt">
              <img src="/pixel.png" alt="Hidden" style="display:none">
              <svg role="img" aria-label="A chart" width="10" height="10"><title>Chart</title></svg>
              <h2>Form</h2>
              <form>
                <label for="name">Your name</label><input id="name" required autocomplete="name">
                <input type="email" aria-label="E-mail">
                <input type="search" placeholder="Search">
                <select><option>One</option></select>
                <input type="hidden" name="token"> <button>Send</button>
              </form>
              <div role="heading" aria-level="3">Media</div>
              <video src="/clip.mp4" controls><track kind="captions" src="/clip.vtt"></video>
              <audio src="/sound.mp3" autoplay></audio>
              <iframe src="https://www.youtube-nocookie.com/embed/abc?autoplay=1" title="Video"></iframe>
            </main>
            <footer>Footer</footer>
            </body></html>
            """,
            "text/html; charset=utf-8"));
        _app.MapGet("/m", () => Page("Mobile menu", "Menu."));
        _app.MapGet("/b", () => Page("B", """<a href="/">Home</a>"""));
        _app.MapGet("/c", () => Page("C", """<a href="/b">B</a>"""));
        _app.MapGet("/admin/panel", () => Page("Admin", "Admin."));
        _app.MapGet("/private/{name}", (string name) => Page("Private " + name, "Private."));
        _app.MapGet("/s/{n:int}", (int n) => Page($"Sitemap page {n}", """<img src="/pixel.png">"""));
        _app.MapGet("/file.pdf", () => Results.Bytes("%PDF-1.4"u8.ToArray(), "application/pdf"));
        _app.MapGet("/download", () => Results.Bytes("%PDF-1.4"u8.ToArray(), "application/pdf", "report.pdf"));
        _app.MapGet("/pixel.png", () => Results.Bytes(Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="), "image/png"));

        // A chain of pages for larger crawls: /many/1 links to /many/2 to /many/9, /many/2 to /many/10 to /many/17, …
        _app.MapGet("/many/{n:int}", (int n) =>
        {
            var links = string.Concat(Enumerable.Range((n * 8) - 6, 8).Select(i => $"""<a href="/many/{i}">Page {i}</a> """));
            return Page($"Many {n}", $"""<img src="/pixel.png"> {links}""");
        });

        _app.MapGet("/slow-index", () => Page(
            "Slow index",
            string.Concat(Enumerable.Range(1, 30).Select(i => $"""<a href="/slow/{i}">Slow {i}</a> """))));
        _app.MapGet("/slow/{n:int}", async (int n, CancellationToken cancellationToken) =>
        {
            await Task.Delay(SlowDelay, cancellationToken);
            return Page($"Slow {n}", """<img src="/pixel.png">""");
        });
    }

    private static IResult Pixel() => Results.Bytes(Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="), "image/png");

    private static IResult Page(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title></head><body><main><h1>{title}</h1>{body}</main></body></html>""",
        "text/html; charset=utf-8");

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}
