using System.Text.Json;
using Eqlio.Cli;
using Eqlio.Tests.Crawling;

namespace Eqlio.Tests.Cli;

/// <summary>A test site for the command line's scans, without the database the crawl tests start.</summary>
public sealed class CliSiteFixture : IAsyncLifetime
{
    public TestSite Site { get; private set; } = null!;

    public async Task InitializeAsync() => Site = await TestSite.StartAsync();

    public async Task DisposeAsync() => await Site.DisposeAsync();
}

/// <summary><c>eqlio scan</c> without a server, in a real browser against the crawl tests' site.</summary>
public sealed class CliScanTests(CliSiteFixture fixture) : IClassFixture<CliSiteFixture>, IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("eqlio-cli-").FullName;

    private TestSite Site => fixture.Site;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task A_crawl_writes_json_and_html_and_follows_robots_txt()
    {
        var json = Path.Combine(_directory, "results.json");
        var html = Path.Combine(_directory, "report.html");
        Site.Reset();

        var run = await CliRun.RunAsync(
            ["scan", Site.Url("/"), "--crawl", "--max-pages", "12", "--max-depth", "1", "--json", json, "--html", html, "--fail-on", "none"]);

        Assert.Equal(CliApp.Clean, run.Code);
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(json));
        var root = document.RootElement;
        Assert.Equal("eqlio-cli-scan", root.GetProperty("format").GetString());
        Assert.Equal("local", root.GetProperty("source").GetString());
        var pages = root.GetProperty("pages").EnumerateArray().ToDictionary(
            page => page.GetProperty("url").GetString()!, page => page);
        Assert.Equal("completed", pages[Site.Url("/a")].GetProperty("status").GetString());
        Assert.Equal("robots", pages[Site.Url("/private/secret")].GetProperty("reason").GetString());
        Assert.Equal("failed", pages[Site.Url("/missing")].GetProperty("status").GetString());
        Assert.DoesNotContain(Site.Url("/a/deep"), pages.Keys);
        Assert.DoesNotContain("/a/deep", Site.Requests);
        Assert.False(Site.WasRequested("/private/"));

        // /a has an image without a text alternative.
        var imageAlt = root.GetProperty("issues").EnumerateArray().Single(issue => issue.GetProperty("ruleId").GetString() == "image-alt");
        Assert.Equal("critical", imageAlt.GetProperty("impact").GetString());
        Assert.Equal("1.1.1", imageAlt.GetProperty("criteria")[0].GetProperty("number").GetString());
        Assert.Contains(Site.Url("/a"), imageAlt.GetProperty("pages").EnumerateArray().Select(p => p.GetString()));

        var report = await File.ReadAllTextAsync(html);
        Assert.StartsWith("<!DOCTYPE html>", report, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en\">", report, StringComparison.Ordinal);
        Assert.Contains("<h1>Accessibility scan</h1>", report, StringComparison.Ordinal);
        Assert.Contains("Images must have alternative text", report, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"JSON written to {json}", run.Out, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sitemap_scan_checks_the_listed_pages_on_the_site_only()
    {
        var run = await CliRun.RunAsync(["scan", "--sitemap", Site.Url("/sitemap_index.xml"), "--json", "-", "--fail-on", "none", "-q"]);

        Assert.Equal(CliApp.Clean, run.Code);
        using var document = JsonDocument.Parse(run.Out);
        var urls = document.RootElement.GetProperty("pages").EnumerateArray().Select(p => p.GetProperty("url").GetString()).ToList();
        Assert.Equal([.. Enumerable.Range(1, 8).Select(i => Site.Url($"/s/{i}")), Site.Url("/private/listed")], urls);
        Assert.DoesNotContain("example.org", run.Out, StringComparison.Ordinal);
        // With JSON on standard output, the summary goes to standard error.
        Assert.Contains("Pages checked: 8 (1 not checked)", run.Err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_exit_code_is_0_for_a_clean_page()
    {
        var run = await CliRun.RunAsync(["scan", Site.Url("/a/deeper")]);

        Assert.Equal(CliApp.Clean, run.Code);
        Assert.Contains("Failures: 0", run.Out, StringComparison.Ordinal);
        Assert.Contains("Result: passed", run.Out, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_exit_code_is_1_when_a_failure_reaches_the_threshold_and_0_below_it()
    {
        // /rules fails image-alt (critical) and target-size (serious, WCAG 2.2 only).
        var serious = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--fail-on", "serious", "-q"]);
        Assert.Equal(CliApp.ThresholdExceeded, serious.Code);
        Assert.Contains("Result: failed: 2 failures of serious severity or worse (--fail-on serious).", serious.Out, StringComparison.Ordinal);

        // In WCAG 2.1 the critical image failure is left, so a critical threshold still fails and none passes.
        var critical = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--wcag", "2.1", "--fail-on", "critical", "-q"]);
        Assert.Equal(CliApp.ThresholdExceeded, critical.Code);
        Assert.DoesNotContain("target-size", critical.Out, StringComparison.Ordinal);

        var none = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--fail-on", "none", "-q"]);
        Assert.Equal(CliApp.Clean, none.Code);
    }

    [Fact]
    public async Task The_exit_code_is_2_when_the_scan_cannot_run()
    {
        var unreachable = await CliRun.RunAsync(["scan", "http://127.0.0.1:1/", "-q"]);
        Assert.Equal(CliApp.Error, unreachable.Code);
        Assert.Contains("No page could be checked.", unreachable.Err, StringComparison.Ordinal);

        // With the internal-network check on, the loopback test site is refused.
        var blocked = await CliRun.RunAsync(["scan", Site.Url("/a/deeper"), "--block-private", "-q"]);
        Assert.Equal(CliApp.Error, blocked.Code);
        Assert.Contains("private or internal network address", blocked.Out, StringComparison.Ordinal);

        var badOption = await CliRun.RunAsync(["scan", Site.Url("/"), "--fail-on", "sometimes"]);
        Assert.Equal(CliApp.Error, badOption.Code);
        Assert.Contains("--fail-on takes", badOption.Err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NO_COLOR_leaves_out_every_colour_and_the_words_still_say_everything()
    {
        var plain = await CliRun.RunAsync(["scan", Site.Url("/rules"), "-q"], terminal: true, variables: new() { ["NO_COLOR"] = "1" });
        var colored = await CliRun.RunAsync(["scan", Site.Url("/rules"), "-q"], terminal: true);

        Assert.DoesNotContain('\u001b', plain.Out + plain.Err);
        Assert.Contains('\u001b', colored.Out);
        Assert.Contains("1. Critical: Images must have alternative text", plain.Out, StringComparison.Ordinal);
        Assert.Contains("Result: failed", plain.Out, StringComparison.Ordinal);
        // Without the colour codes both outputs read the same.
        Assert.Equal(plain.Out, System.Text.RegularExpressions.Regex.Replace(colored.Out, "\u001b\\[[0-9;]*m", string.Empty));
    }

    [Fact]
    public async Task Turkish_names_the_rules_criteria_and_report_in_turkish()
    {
        var html = Path.Combine(_directory, "rapor.html");
        var run = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--lang", "tr", "--html", html, "-q"]);

        Assert.Equal(CliApp.ThresholdExceeded, run.Code);
        Assert.Contains("Erişilebilirlik taraması", run.Out, StringComparison.Ordinal);
        Assert.Contains("Metin Dışı İçerik", run.Out, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"tr\">", await File.ReadAllTextAsync(html), StringComparison.Ordinal);
    }
}

/// <summary>Runs the command line in the test process with captured output.</summary>
internal static class CliRun
{
    public sealed record Result(int Code, string Out, string Err);

    public static async Task<Result> RunAsync(
        string[] args, bool terminal = false, Dictionary<string, string>? variables = null, HttpMessageHandler? server = null)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var env = new CliApp.CliEnvironment(output, error, name => variables?.GetValueOrDefault(name), !terminal, server);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var code = await CliApp.RunAsync(args, env, timeout.Token);
        return new Result(code, output.ToString(), error.ToString());
    }
}
