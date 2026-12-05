using System.Text.Json;
using Eqlio.Cli;
using Eqlio.Tests.Crawling;

namespace Eqlio.Tests.Cli;

/// <summary><c>--baseline</c>, <c>--serve</c> and <c>--markdown</c>, in a real browser.</summary>
public sealed class CliBaselineTests(CliSiteFixture fixture) : IClassFixture<CliSiteFixture>, IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("eqlio-cli-baseline-").FullName;

    private TestSite Site => fixture.Site;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task With_a_baseline_known_failures_pass_and_a_new_failure_fails()
    {
        var baseline = Path.Combine(_directory, "baseline.json");

        // Without the file the scan stops before it starts.
        var missing = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--baseline", baseline, "-q"]);
        Assert.Equal(CliApp.Error, missing.Code);
        Assert.Contains("Create it with --update-baseline", missing.Err, StringComparison.Ordinal);

        // In WCAG 2.1 /rules fails only image-alt; the baseline accepts it, and writing it exits with 0.
        var update = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--wcag", "2.1", "--baseline", baseline, "--update-baseline", "-q"]);
        Assert.Equal(CliApp.Clean, update.Code);
        Assert.Contains($"Baseline written to {baseline} (1 failures)", update.Out, StringComparison.Ordinal);
        using (var file = JsonDocument.Parse(await File.ReadAllTextAsync(baseline)))
        {
            Assert.Equal("eqlio-baseline", file.RootElement.GetProperty("format").GetString());
            var entry = Assert.Single(file.RootElement.GetProperty("issues").EnumerateArray());
            Assert.Equal("image-alt", entry.GetProperty("ruleId").GetString());
            Assert.Equal(64, entry.GetProperty("fingerprint").GetString()!.Length);
        }

        // The same failures again: the critical image failure is known, so even --fail-on minor passes.
        var known = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--wcag", "2.1", "--baseline", baseline, "-q"]);
        Assert.Equal(CliApp.Clean, known.Code);
        Assert.Contains("Baseline: " + baseline + ": 0 new failures, 1 known, 0 listed in the baseline not found", known.Out, StringComparison.Ordinal);
        Assert.Contains("1. Critical (known): Images must have alternative text", known.Out, StringComparison.Ordinal);
        Assert.Contains("Result: passed: no new failures of minor severity or worse; 1 known failures are in the baseline.", known.Out, StringComparison.Ordinal);

        // WCAG 2.2 adds target-size (serious): a new failure, which fails the build; the known one is still listed.
        var json = Path.Combine(_directory, "results.json");
        var added = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--baseline", baseline, "--fail-on", "serious", "--json", json, "-q"]);
        Assert.Equal(CliApp.ThresholdExceeded, added.Code);
        Assert.Contains("1. Serious (new):", added.Out, StringComparison.Ordinal);
        Assert.Contains("Result: failed: 1 new failures of serious severity or worse (--fail-on serious); 1 known failures are in the baseline.", added.Out, StringComparison.Ordinal);
        using (var results = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
        {
            var root = results.RootElement;
            Assert.True(root.GetProperty("failed").GetBoolean());
            Assert.Equal(1, root.GetProperty("baseline").GetProperty("newFailures").GetInt32());
            Assert.Equal(1, root.GetProperty("baseline").GetProperty("knownFailures").GetInt32());
            var issues = root.GetProperty("issues").EnumerateArray().Where(i => i.GetProperty("kind").GetString() == "violation")
                .ToDictionary(i => i.GetProperty("ruleId").GetString()!, i => i.GetProperty("new").GetBoolean());
            Assert.False(issues["image-alt"]);
            Assert.True(issues["target-size"]);
        }

        // The results of a scan work as a baseline too: with this scan's results nothing is new.
        var fromResults = await CliRun.RunAsync(["scan", Site.Url("/rules"), "--baseline", json, "-q"]);
        Assert.Equal(CliApp.Clean, fromResults.Code);

        // A page without the image: the baseline's failure is counted as no longer found.
        var clean = await CliRun.RunAsync(["scan", Site.Url("/a/deeper"), "--baseline", baseline, "-q"]);
        Assert.Equal(CliApp.Clean, clean.Code);
        Assert.Contains("0 new failures, 0 known, 1 listed in the baseline not found", clean.Out, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_scan_that_checks_nothing_leaves_the_baseline_alone()
    {
        var baseline = Path.Combine(_directory, "baseline.json");
        await File.WriteAllTextAsync(baseline, """{"format":"eqlio-baseline","version":1,"issues":[]}""");
        var before = await File.ReadAllTextAsync(baseline);

        var run = await CliRun.RunAsync(["scan", "http://127.0.0.1:1/", "--baseline", baseline, "--update-baseline", "-q"]);

        Assert.Equal(CliApp.Error, run.Code);
        Assert.Contains("the baseline was not changed", run.Err, StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllTextAsync(baseline));

        await File.WriteAllTextAsync(baseline, "{}");
        var broken = await CliRun.RunAsync(["scan", Site.Url("/a/deeper"), "--baseline", baseline, "-q"]);
        Assert.Equal(CliApp.Error, broken.Code);
        Assert.Contains("neither a baseline file nor", broken.Err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_build_directory_is_served_crawled_and_summarised_in_markdown()
    {
        var site = Path.Combine(_directory, "dist");
        Directory.CreateDirectory(Path.Combine(site, "docs"));
        await File.WriteAllTextAsync(Path.Combine(site, "index.html"),
            """<!DOCTYPE html><html lang="en"><head><title>Home</title></head><body><main><h1>Home</h1><a href="docs/">Docs</a> <a href="about">About</a></main></body></html>""");
        await File.WriteAllTextAsync(Path.Combine(site, "about.html"),
            """<!DOCTYPE html><html lang="en"><head><title>About</title></head><body><main><h1>About</h1><img src="logo.png"></main></body></html>""");
        await File.WriteAllTextAsync(Path.Combine(site, "docs", "index.html"),
            """<!DOCTYPE html><html lang="en"><head><title>Docs</title></head><body><main><h1>Docs | *guide*</h1><a href="../missing">Missing</a></main></body></html>""");
        var markdown = Path.Combine(_directory, "summary.md");

        var run = await CliRun.RunAsync(["scan", "--serve", site, "--crawl", "--markdown", markdown, "--json", "-", "-q"]);

        Assert.Equal(CliApp.ThresholdExceeded, run.Code);
        using var document = JsonDocument.Parse(run.Out);
        var pages = document.RootElement.GetProperty("pages").EnumerateArray()
            .ToDictionary(p => new Uri(p.GetProperty("url").GetString()!).AbsolutePath, p => p.GetProperty("status").GetString());
        Assert.Equal("completed", pages["/"]);
        Assert.Equal("completed", pages["/docs/"]);
        Assert.Equal("completed", pages["/about"]);
        Assert.Equal("failed", pages["/missing"]);
        Assert.StartsWith("http://127.0.0.1:", document.RootElement.GetProperty("url").GetString(), StringComparison.Ordinal);

        var summary = await File.ReadAllTextAsync(markdown);
        Assert.StartsWith("## Accessibility scan\n", summary, StringComparison.Ordinal);
        Assert.Contains("**Result:** failed: 1 failures of minor severity or worse (--fail-on minor).", summary, StringComparison.Ordinal);
        Assert.Contains("1. **Critical**: Images must have alternative text", summary, StringComparison.Ordinal);
        Assert.Contains("[`image-alt`](https://", summary, StringComparison.Ordinal);

        // The directory is no longer served once the scan has ended.
        using var http = new HttpClient();
        var origin = new Uri(document.RootElement.GetProperty("url").GetString()!);
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => http.GetAsync(origin));
    }

    [Fact]
    public async Task Serve_refuses_combinations_it_cannot_honour()
    {
        var notThere = await CliRun.RunAsync(["scan", "--serve", Path.Combine(_directory, "nope")]);
        Assert.Equal(CliApp.Error, notThere.Code);
        Assert.Contains("does not exist", notThere.Err, StringComparison.Ordinal);

        var address = await CliRun.RunAsync(["scan", "https://example.org/", "--serve", _directory]);
        Assert.Contains("give the page as a path", address.Err, StringComparison.Ordinal);

        var blocked = await CliRun.RunAsync(["scan", "--serve", _directory, "--block-private"]);
        Assert.Contains("--block-private refuses", blocked.Err, StringComparison.Ordinal);

        var update = await CliRun.RunAsync(["scan", Site.Url("/"), "--update-baseline"]);
        Assert.Contains("--update-baseline needs --baseline", update.Err, StringComparison.Ordinal);
    }

    [Fact]
    public void Markdown_escapes_text_and_fences_code()
    {
        Assert.Equal(@"a \*b\* \<script\> \| \[x\](y)", MarkdownReport.Text("a *b* <script> | [x](y)"));
        Assert.Equal("``a`b``", MarkdownReport.Code("a`b"));
        Assert.Equal("`` `a ``", MarkdownReport.Code("`a"));
        Assert.Equal("`div > p`", MarkdownReport.Code("div > p"));
    }
}
