using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Eqlio.Cli;

namespace Eqlio.Tests.Cli;

/// <summary><c>eqlio scan &lt;directory&gt;</c>: the pages of a build directory, a single-page app and a base path, in a real browser.</summary>
public sealed class CliDirectoryTests : IDisposable
{
    private const string Page = """<!DOCTYPE html><html lang="en"><head><title>{0}</title></head><body><main><h1>{0}</h1>{1}</main></body></html>""";

    private readonly string _directory = Directory.CreateTempSubdirectory("eqlio-cli-directory-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static string Html(string title, string body = "") => string.Format(System.Globalization.CultureInfo.InvariantCulture, Page, title, body);

    [Fact]
    public async Task Every_html_file_of_a_directory_is_checked_and_shown_as_a_path()
    {
        var site = Path.Combine(_directory, "dist");
        Directory.CreateDirectory(Path.Combine(site, "docs"));
        Directory.CreateDirectory(Path.Combine(site, ".cache"));
        Directory.CreateDirectory(Path.Combine(site, "assets"));
        // No links between the pages: they are found in the directory, not by a crawl.
        await File.WriteAllTextAsync(Path.Combine(site, "index.html"), Html("Home"));
        await File.WriteAllTextAsync(Path.Combine(site, "about.html"), Html("About", """<img src="assets/logo.png">"""));
        await File.WriteAllTextAsync(Path.Combine(site, "price list.html"), Html("Prices"));
        await File.WriteAllTextAsync(Path.Combine(site, "docs", "index.html"), Html("Docs"));
        await File.WriteAllTextAsync(Path.Combine(site, "docs", "guide.htm"), Html("Guide"));
        await File.WriteAllTextAsync(Path.Combine(site, ".cache", "stale.html"), Html("Stale"));
        await File.WriteAllBytesAsync(Path.Combine(site, "assets", "logo.png"), [0x89, 0x50, 0x4e, 0x47]);
        var html = Path.Combine(_directory, "report.html");

        var run = await CliRun.RunAsync(["scan", site, "--json", "-", "--html", html, "--fail-on", "none", "-q"]);

        Assert.Equal(CliApp.Clean, run.Code);
        using var document = JsonDocument.Parse(run.Out);
        var root = document.RootElement;
        Assert.Equal(site, root.GetProperty("directory").GetString());
        Assert.False(root.TryGetProperty("url", out _));
        var pages = root.GetProperty("pages").EnumerateArray()
            .ToDictionary(p => p.GetProperty("url").GetString()!, p => p.GetProperty("status").GetString());
        Assert.Equal(["/", "/about.html", "/docs/", "/docs/guide.htm", "/price%20list.html"], pages.Keys);
        Assert.All(pages.Values, status => Assert.Equal("completed", status));

        var imageAlt = root.GetProperty("issues").EnumerateArray().Single(i => i.GetProperty("ruleId").GetString() == "image-alt");
        Assert.Equal(["/about.html"], imageAlt.GetProperty("pages").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal("/about.html", imageAlt.GetProperty("example").GetProperty("pageUrl").GetString());

        // The temporary server's address is nowhere in the results.
        Assert.DoesNotContain("127.0.0.1", run.Out, StringComparison.Ordinal);
        var report = await File.ReadAllTextAsync(html);
        Assert.DoesNotContain("127.0.0.1", report, StringComparison.Ordinal);
        Assert.Contains($"<dt>Directory</dt><dd>{site}</dd>", report, StringComparison.Ordinal);
        Assert.Contains("Directory: " + site, run.Err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_single_page_app_is_crawled_through_its_routes_with_spa()
    {
        var app = Path.Combine(_directory, "app");
        Directory.CreateDirectory(app);
        await File.WriteAllTextAsync(Path.Combine(app, "index.html"), SpaPage("/"));

        // Without --spa the routes are not files in the directory: the server answers 404 and they are not checked.
        var plain = await CliRun.RunAsync(["scan", app, "--crawl", "--json", "-", "--fail-on", "none", "-q"]);
        Assert.Equal(CliApp.Clean, plain.Code);
        using (var document = JsonDocument.Parse(plain.Out))
        {
            var pages = Statuses(document);
            Assert.Equal("completed", pages["/"]);
            Assert.Equal("failed", pages["/about"]);
        }

        var spa = await CliRun.RunAsync(["scan", app, "--spa", "--json", "-", "--fail-on", "none", "-q"]);
        Assert.Equal(CliApp.Clean, spa.Code);
        using (var document = JsonDocument.Parse(spa.Out))
        {
            var pages = document.RootElement.GetProperty("pages").EnumerateArray().ToDictionary(
                p => p.GetProperty("url").GetString()!, p => (Status: p.GetProperty("status").GetString(), Title: p.GetProperty("title").GetString()));
            Assert.Equal(("completed", "Home"), pages["/"]);
            Assert.Equal(("completed", "About"), pages["/about"]);
            Assert.Equal(("completed", "Team"), pages["/about/team"]);
        }
    }

    [Fact]
    public async Task A_site_under_a_base_path_is_served_there()
    {
        var app = Path.Combine(_directory, "app");
        Directory.CreateDirectory(Path.Combine(app, "docs"));
        await File.WriteAllTextAsync(Path.Combine(app, "index.html"), SpaPage("/app/"));
        await File.WriteAllTextAsync(Path.Combine(app, "docs", "index.html"), Html("Docs", """<a href="/other/">Outside</a>"""));

        var files = await CliRun.RunAsync(["scan", app, "--base-path", "app", "--json", "-", "--fail-on", "none", "-q"]);
        Assert.Equal(CliApp.Clean, files.Code);
        using (var document = JsonDocument.Parse(files.Out))
        {
            Assert.Equal(["/app/", "/app/docs/"], Statuses(document).Keys);
        }

        var spa = await CliRun.RunAsync(["scan", app, "--spa", "--base-path", "/app/", "--json", "-", "--fail-on", "none", "-q"]);
        Assert.Equal(CliApp.Clean, spa.Code);
        using (var document = JsonDocument.Parse(spa.Out))
        {
            var pages = Statuses(document);
            Assert.Equal("completed", pages["/app/"]);
            Assert.Equal("completed", pages["/app/about"]);
            Assert.Equal("completed", pages["/app/about/team"]);
            Assert.Equal("/app/", document.RootElement.GetProperty("url").GetString());
        }

        // Paths outside the base path are not the site's, also with the fallback.
        await using var site = StaticSite.Start(app, "/app/", spa: true);
        var outside = await RawGetAsync(site.Origin, "/about");
        Assert.StartsWith("HTTP/1.1 404", outside, StringComparison.Ordinal);
        var redirect = await RawGetAsync(site.Origin, "/app");
        Assert.StartsWith("HTTP/1.1 301", redirect, StringComparison.Ordinal);
        Assert.Contains("Location: /app/", redirect, StringComparison.OrdinalIgnoreCase);
        // A missing file with an extension is not answered with the app's page.
        Assert.StartsWith("HTTP/1.1 404", await RawGetAsync(site.Origin, "/app/missing.js"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Files_outside_the_directory_are_refused()
    {
        var site = Path.Combine(_directory, "dist");
        Directory.CreateDirectory(Path.Combine(site, "inner"));
        await File.WriteAllTextAsync(Path.Combine(_directory, "secret.txt"), "TOP-SECRET");
        await File.WriteAllTextAsync(Path.Combine(_directory, "dist-other.html"), "TOP-SECRET");
        await File.WriteAllTextAsync(Path.Combine(site, "index.html"), Html("Home"));
        await File.WriteAllTextAsync(Path.Combine(site, "inner", "page.html"), Html("Inner"));
        File.CreateSymbolicLink(Path.Combine(site, "leak.txt"), Path.Combine(_directory, "secret.txt"));
        Directory.CreateSymbolicLink(Path.Combine(site, "up"), _directory);
        File.CreateSymbolicLink(Path.Combine(site, "alias.html"), Path.Combine(site, "inner", "page.html"));

        await using var server = StaticSite.Start(site);
        string[] attempts =
        [
            "/../secret.txt",
            "/%2e%2e/secret.txt",
            "/..%2fsecret.txt",
            "/..%5csecret.txt",
            "/inner/..%2f..%2fsecret.txt",
            "/%2e%2e%2f%2e%2e%2fsecret.txt",
            "/../dist-other.html",
            "/leak.txt",
            "/up/secret.txt",
            "/secret.txt%00.html",
        ];
        foreach (var attempt in attempts)
        {
            var response = await RawGetAsync(server.Origin, attempt);
            Assert.DoesNotContain("TOP-SECRET", response, StringComparison.Ordinal);
            Assert.Matches(@"^HTTP/1\.1 (400|404)", response);
        }

        Assert.Null(server.Find("/../secret.txt"));
        Assert.Null(server.Find("/..%2Fsecret.txt"));
        Assert.Null(server.Find("/leak.txt"));
        Assert.Null(server.Find("/up/secret.txt"));
        // Pages found in the directory leave out symbolic links.
        Assert.Equal(["/", "/inner/page.html"], server.HtmlPages());

        // A link that stays inside the directory is served.
        Assert.Contains("<h1>Inner</h1>", await RawGetAsync(server.Origin, "/alias.html"), StringComparison.Ordinal);
        Assert.StartsWith("HTTP/1.1 405", await RawGetAsync(server.Origin, "/", "POST"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_server_is_stopped_when_the_scan_fails_or_is_stopped()
    {
        var site = Path.Combine(_directory, "dist");
        Directory.CreateDirectory(site);
        await File.WriteAllTextAsync(Path.Combine(site, "index.html"), Html("Home"));

        // Stopped while the directory is served (Ctrl+C).
        Uri? origin = null;
        using (var stop = new CancellationTokenSource())
        {
            var env = new CliApp.CliEnvironment(TextWriter.Null, TextWriter.Null, _ => null, true, SiteStarted: started =>
            {
                origin = started;
                stop.Cancel();
            });
            var code = await CliApp.RunAsync(["scan", site, "-q"], env, stop.Token);
            Assert.Equal(CliApp.Error, code);
        }

        Assert.NotNull(origin);
        await AssertStoppedAsync(origin);

        // An unexpected error while the directory is served.
        origin = null;
        var failing = new CliApp.CliEnvironment(TextWriter.Null, TextWriter.Null, _ => null, true, SiteStarted: started =>
        {
            origin = started;
            throw new InvalidOperationException("boom");
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => CliApp.RunAsync(["scan", site, "-q"], failing, CancellationToken.None));
        Assert.NotNull(origin);
        await AssertStoppedAsync(origin);

        // A directory without HTML files stops with 2, and the server is stopped too.
        var empty = Path.Combine(_directory, "empty");
        Directory.CreateDirectory(empty);
        origin = null;
        using var error = new StringWriter();
        var none = new CliApp.CliEnvironment(TextWriter.Null, error, _ => null, true, SiteStarted: started => origin = started);
        Assert.Equal(CliApp.Error, await CliApp.RunAsync(["scan", empty, "-q"], none, CancellationToken.None));
        Assert.Contains("There are no HTML files in", error.ToString(), StringComparison.Ordinal);
        await AssertStoppedAsync(origin!);
    }

    [Fact]
    public async Task Directory_options_are_checked()
    {
        // With --serve, a positional starting with / is a page path; a relative one naming a directory is a mistake.
        var twice = await CliRun.RunAsync(["scan", Path.GetRelativePath(Environment.CurrentDirectory, _directory), "--serve", _directory]);
        Assert.Equal(CliApp.Error, twice.Code);
        Assert.Contains("Give the directory once", twice.Err, StringComparison.Ordinal);

        var spaWithoutDirectory = await CliRun.RunAsync(["scan", "https://example.org/", "--spa"]);
        Assert.Contains("--spa and --base-path work only when a directory is scanned", spaWithoutDirectory.Err, StringComparison.Ordinal);

        var badBase = await CliRun.RunAsync(["scan", _directory, "--base-path", "/a/../b/"]);
        Assert.Contains("--base-path needs a path", badBase.Err, StringComparison.Ordinal);

        var outside = await CliRun.RunAsync(["scan", "/docs/", "--serve", _directory, "--base-path", "/app/"]);
        Assert.Contains("outside the base path /app/", outside.Err, StringComparison.Ordinal);

        var server = await CliRun.RunAsync(["scan", _directory, "--server", "https://eqlio.example", "--project", Guid.NewGuid().ToString()]);
        Assert.Contains("A directory works only without --server", server.Err, StringComparison.Ordinal);

        var neither = await CliRun.RunAsync(["scan", Path.Combine(_directory, "nope")]);
        Assert.Contains("is neither a full http or https address nor a directory", neither.Err, StringComparison.Ordinal);

        Assert.Equal("/", StaticSite.NormalizeBasePath(null));
        Assert.Equal("/", StaticSite.NormalizeBasePath("/"));
        Assert.Equal("/app/", StaticSite.NormalizeBasePath("app"));
        Assert.Equal("/my%20app/v2/", StaticSite.NormalizeBasePath("/my app/v2"));
        Assert.Null(StaticSite.NormalizeBasePath("/app/?x"));
    }

    /// <summary>A single-page app that routes in the browser: the view comes from the address, links are its routes.</summary>
    private static string SpaPage(string basePath) => $$"""
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>App</title></head>
        <body><nav aria-label="Main"></nav><main id="view"></main>
        <script>
        const base = "{{basePath}}";
        const routes = { "": "Home", "about": "About", "about/team": "Team" };
        const route = location.pathname.startsWith(base) ? location.pathname.slice(base.length).replace(/\/$/, "") : null;
        const name = route !== null && route in routes ? routes[route] : "Not found";
        document.title = name;
        document.getElementById("view").innerHTML = "<h1>" + name + "</h1>";
        document.querySelector("nav").innerHTML = Object.keys(routes).map(r => '<a href="' + base + r + '">' + routes[r] + "</a>").join(" ");
        </script></body></html>
        """;

    private static Dictionary<string, string?> Statuses(JsonDocument document) => document.RootElement.GetProperty("pages").EnumerateArray()
        .ToDictionary(p => p.GetProperty("url").GetString()!, p => p.GetProperty("status").GetString());

    private static async Task AssertStoppedAsync(Uri origin)
    {
        using var client = new TcpClient();
        await Assert.ThrowsAnyAsync<SocketException>(() => client.ConnectAsync(IPAddress.Loopback, origin.Port));
    }

    /// <summary>Sends the request line as written, without the normalisation an HTTP client applies to the path.</summary>
    private static async Task<string> RawGetAsync(Uri origin, string path, string method = "GET")
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, origin.Port);
        await using var stream = client.GetStream();
        var request = Encoding.ASCII.GetBytes($"{method} {path} HTTP/1.1\r\nHost: 127.0.0.1:{origin.Port}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(request);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await reader.ReadToEndAsync(timeout.Token);
    }
}
