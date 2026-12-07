using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Eqlio.Cli;
using Eqlio.Core.Scans;

namespace Eqlio.Tests.Cli;

/// <summary><c>eqlio scan --comment</c> in a real browser, and <c>eqlio comment</c> against fake GitHub and GitLab APIs.</summary>
public sealed class CliCommentTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("eqlio-cli-comment-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private const string Index = """
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Home</title></head>
        <body><main><h1>Home</h1><p><a href="about.html">About</a></p></main></body></html>
        """;

    private const string AboutBroken = """
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>About</title></head>
        <body><main><h1>About</h1><img src="logo.png" width="40" height="40"></main></body></html>
        """;

    private const string AboutFixed = """
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>About</title></head>
        <body><main><h1>About</h1><img src="logo.png" width="40" height="40" alt="Eqlio"></main></body></html>
        """;

    // A link whose only content is a script: it has no name, and its HTML carries the script into the results.
    private const string Contact = """
        <!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Contact</title></head>
        <body><main><h1>Contact</h1><p><a href="/x" id="evil"><script>document.title = "```pwned"</script></a></p></main></body></html>
        """;

    [Fact]
    public async Task The_comment_shows_new_failures_then_fixed_ones_and_keeps_html_in_code_blocks()
    {
        var site = Path.Combine(_directory, "site");
        Directory.CreateDirectory(site);
        await File.WriteAllTextAsync(Path.Combine(site, "index.html"), Index);
        await File.WriteAllTextAsync(Path.Combine(site, "about.html"), AboutBroken);
        var baseline = Path.Combine(_directory, "baseline.json");
        var comment = Path.Combine(_directory, "comment.md");

        // The baseline accepts the image on /about.
        var update = await CliRun.RunAsync(["scan", site, "--wcag", "2.1", "--baseline", baseline, "--update-baseline", "-q"]);
        Assert.Equal(CliApp.Clean, update.Code);

        // A change adds a page with a nameless link that holds a script: the comment shows it as new.
        await File.WriteAllTextAsync(Path.Combine(site, "contact.html"), Contact);
        var added = await CliRun.RunAsync([
            "scan", site, "--wcag", "2.1", "--baseline", baseline, "--comment", comment,
            "--report-url", "https://ci.example.org/runs/1", "-q",
        ]);
        Assert.Equal(CliApp.ThresholdExceeded, added.Code);
        Assert.Contains($"Pull request comment written to {comment}", added.Out, StringComparison.Ordinal);
        var text = await File.ReadAllTextAsync(comment);
        Assert.StartsWith(CommentReport.Marker + "\n", text, StringComparison.Ordinal);
        Assert.Contains("## Accessibility scan: 1 new, 0 fixed, 1 still there", text, StringComparison.Ordinal);
        Assert.Contains("| Severity | New | Fixed | Still there |", text, StringComparison.Ordinal);
        Assert.Contains("| Critical | 0 | 0 | 1 |", text, StringComparison.Ordinal);
        Assert.Contains("| Serious | 1 | 0 | 0 |", text, StringComparison.Ordinal);
        Assert.Contains("### New failures", text, StringComparison.Ordinal);
        Assert.Contains("[`link-name`](", text, StringComparison.Ordinal);
        Assert.Contains("WCAG 2.4.4", text, StringComparison.Ordinal);
        Assert.Contains("Element: `/contact.html`", text, StringComparison.Ordinal);
        Assert.Contains("[Full report](https://ci.example.org/runs/1)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("image-alt", text, StringComparison.Ordinal);
        AssertMarkupOnlyInCodeBlocks(text, "<script");
        Assert.Contains("````html", text, StringComparison.Ordinal);

        // The change fixes the image: the comment lists it as fixed.
        await File.WriteAllTextAsync(Path.Combine(site, "about.html"), AboutFixed);
        File.Delete(Path.Combine(site, "contact.html"));
        var fixedRun = await CliRun.RunAsync(["scan", site, "--wcag", "2.1", "--baseline", baseline, "--comment", comment, "--comment-lang", "tr", "-q"]);
        Assert.Equal(CliApp.Clean, fixedRun.Code);
        text = await File.ReadAllTextAsync(comment);
        Assert.Contains("## Erişilebilirlik taraması: 0 yeni, 1 düzelen, 0 süren", text, StringComparison.Ordinal);
        Assert.Contains("| Kritik | 0 | 1 | 0 |", text, StringComparison.Ordinal);
        Assert.Contains("### Düzelen hatalar", text, StringComparison.Ordinal);
        Assert.Contains("(`image-alt`), `/about.html`, `img`", text, StringComparison.Ordinal);

        // The baseline names the page /about, as a crawl does; a scan of every file checks it as /about.html.
        var crawled = await File.ReadAllTextAsync(baseline);
        await File.WriteAllTextAsync(baseline, crawled.Replace("\"/about.html\"", "\"/about\"", StringComparison.Ordinal));
        var renamed = await CliRun.RunAsync(["scan", site, "--wcag", "2.1", "--baseline", baseline, "--comment", "-", "-q"]);
        Assert.Contains("0 new, 1 fixed, 0 still there", renamed.Out, StringComparison.Ordinal);
        Assert.Contains("Tam rapor işin yapıtlarında.", text, StringComparison.Ordinal);

        // A scan of another page does not call the image fixed: its page was not checked.
        var other = await CliRun.RunAsync(["scan", "/index.html", "--serve", site, "--baseline", baseline, "--comment", "-", "-q"]);
        Assert.Equal(CliApp.Clean, other.Code);
        Assert.Contains("0 new, 0 fixed, 0 still there", other.Out, StringComparison.Ordinal);
        Assert.Contains("1 failures in the baseline are on pages this scan did not check", other.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void Html_is_fenced_cut_and_the_comment_stays_within_the_size_limit()
    {
        var html = "<img src=x onerror=\"alert(1)\">```\n" + new string('a', 1000);
        var block = CommentReport.CodeBlock(html, "   ");
        Assert.StartsWith("   ````html\n", block, StringComparison.Ordinal);
        Assert.EndsWith("   ````\n", block, StringComparison.Ordinal);
        Assert.Contains(" …\n", block, StringComparison.Ordinal);
        Assert.True(block.Length < CommentReport.MaxHtml + 40);

        var issues = Enumerable.Range(0, 60).Select(i => new CliIssue
        {
            Kind = ScanIssueKind.Violation,
            RuleId = $"rule-{i}",
            Impact = "serious",
            Help = new string('h', 3000) + "<script>alert(1)</script>",
            OccurrenceCount = 1,
            Pages = ["/"],
            Example = new CliExample("/", "#x", "<div onclick=\"alert(1)\">" + new string('x', 2000) + "</div>"),
            New = true,
        }).ToList();
        var report = new CliReport
        {
            Source = "local",
            Language = "en",
            FailOn = "minor",
            Failed = true,
            Summary = CliReport.Summarize(issues, 1, 0, false),
            Issues = issues,
            Baseline = new CliBaseline("b.json", 0, 60, 0, 0, false),
        };

        var text = CommentReport.Build(report, "en", CommentReport.MostIssues);
        Assert.True(text.Length <= CommentReport.MaxLength, $"{text.Length} characters");
        Assert.Contains("(first 50 of 60)", text, StringComparison.Ordinal);
        Assert.Contains("The comment was shortened to stay within the size limit", text, StringComparison.Ordinal);
        Assert.Contains("more in the full report.", text, StringComparison.Ordinal);
        // The rule's name is text, with its markup escaped; the element's HTML is in a code block.
        Assert.Contains(@"\<script\>alert(1)\</script\>", text, StringComparison.Ordinal);
        AssertMarkupOnlyInCodeBlocks(text, "<div onclick");

        // Without a baseline every failure is listed, with a note on what a baseline adds.
        var plain = CommentReport.Build(report with { Baseline = null }, "de", 3);
        Assert.Contains("| Schweregrad | Verstöße |", plain, StringComparison.Ordinal);
        Assert.Contains("57 weitere im vollständigen Bericht.", plain, StringComparison.Ordinal);
        Assert.Contains("Es wurde keine Baseline angegeben", plain, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_second_run_updates_the_comment_instead_of_adding_one(bool gitHub)
    {
        var api = new FakeApi(gitHub);
        // Comments by people, more than one page of them, before the first run.
        for (var i = 0; i < 130; i++)
        {
            api.Add($"comment {i}");
        }

        var file = Path.Combine(_directory, "comment.md");
        await File.WriteAllTextAsync(file, CommentReport.Marker + "\n## First run\n");
        var variables = gitHub
            ? new Dictionary<string, string> { ["GITHUB_TOKEN"] = "gh-token", ["GITHUB_REPOSITORY"] = "owner/site", ["GITHUB_API_URL"] = "https://api.github.test" }
            : new Dictionary<string, string>
            {
                ["EQLIO_GITLAB_TOKEN"] = "gl-token", ["CI_PROJECT_ID"] = "group/site", ["CI_API_V4_URL"] = "https://gitlab.test/api/v4",
                ["CI_MERGE_REQUEST_IID"] = "7",
            };
        string[] args = gitHub ? ["comment", file, "--github", "--pr", "7"] : ["comment", file, "--gitlab"];

        var first = await CliRun.RunAsync(args, variables: variables, server: api);
        Assert.Equal(CliApp.Clean, first.Code);
        Assert.Contains("Posted the comment", first.Out, StringComparison.Ordinal);
        Assert.Equal(131, api.Comments.Count);

        await File.WriteAllTextAsync(file, CommentReport.Marker + "\n## Second run\n");
        var second = await CliRun.RunAsync(args, variables: variables, server: api);
        Assert.Equal(CliApp.Clean, second.Code);
        Assert.Contains("Updated the comment", second.Out, StringComparison.Ordinal);
        Assert.Equal(131, api.Comments.Count);
        var ours = Assert.Single(api.Comments, c => c.Body.StartsWith(CommentReport.Marker, StringComparison.Ordinal));
        Assert.Contains("Second run", ours.Body, StringComparison.Ordinal);
        Assert.All(api.Requests, request => Assert.Contains(gitHub ? "/repos/owner/site/issues/" : "/projects/group%2Fsite/merge_requests/7/notes", request, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_token_that_may_not_write_or_a_run_without_a_request_skips_the_comment()
    {
        var file = Path.Combine(_directory, "comment.md");
        await File.WriteAllTextAsync(file, CommentReport.Marker + "\nbody\n");
        var variables = new Dictionary<string, string> { ["GITHUB_TOKEN"] = "read-only", ["GITHUB_REPOSITORY"] = "owner/site" };

        var refused = await CliRun.RunAsync(["comment", file, "--github", "--pr", "3"], variables: variables, server: new FakeApi(true) { Refuse = true });
        Assert.Equal(CliApp.Clean, refused.Code);
        Assert.Contains("refused the token (403)", refused.Out, StringComparison.Ordinal);

        var noRequest = await CliRun.RunAsync(["comment", file, "--github"], variables: variables, server: new FakeApi(true));
        Assert.Equal(CliApp.Clean, noRequest.Code);
        Assert.Contains("not for a pull request", noRequest.Out, StringComparison.Ordinal);

        var noToken = await CliRun.RunAsync(["comment", file, "--gitlab", "--merge-request", "2", "--project", "1", "--api-url", "https://gitlab.test/api/v4"], server: new FakeApi(false));
        Assert.Equal(CliApp.Clean, noToken.Code);
        Assert.Contains("EQLIO_GITLAB_TOKEN is not set", noToken.Out, StringComparison.Ordinal);

        // Only a comment the scan wrote is posted.
        await File.WriteAllTextAsync(file, "anything else");
        var foreign = await CliRun.RunAsync(["comment", file, "--github", "--pr", "3"], variables: variables, server: new FakeApi(true));
        Assert.Equal(CliApp.Error, foreign.Code);
    }

    /// <summary>Every line holding <paramref name="markup"/> is inside a fenced code block.</summary>
    private static void AssertMarkupOnlyInCodeBlocks(string markdown, string markup)
    {
        string? fence = null;
        var seen = false;
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.TrimStart();
            if (fence is null && line.StartsWith("```", StringComparison.Ordinal))
            {
                fence = new string('`', line.TakeWhile(c => c == '`').Count());
                continue;
            }

            if (fence is not null && line.TrimEnd() == fence)
            {
                fence = null;
                continue;
            }

            if (line.Contains(markup, StringComparison.Ordinal))
            {
                Assert.True(fence is not null, $"Outside a code block: {raw}");
                seen = true;
            }
        }

        Assert.Null(fence);
        Assert.True(seen, $"{markup} is not in the comment");
    }

    /// <summary>A pull request's comments (GitHub) or a merge request's notes (GitLab), kept in memory.</summary>
    private sealed class FakeApi(bool gitHub) : HttpMessageHandler
    {
        private long _next = 1000;

        public List<(long Id, string Body)> Comments { get; } = [];

        public List<string> Requests { get; } = [];

        public bool Refuse { get; init; }

        public void Add(string body) => Comments.Add((_next++, body));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!;
            Requests.Add(url.AbsoluteUri);
            var authorized = gitHub
                ? request.Headers.Authorization?.Parameter is { Length: > 0 }
                : request.Headers.TryGetValues("PRIVATE-TOKEN", out var tokens) && tokens.Single() == "gl-token";
            if (!authorized)
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }

            if (request.Method == HttpMethod.Get)
            {
                var query = System.Web.HttpUtility.ParseQueryString(url.Query);
                var page = int.Parse(query["page"] ?? "1");
                var size = int.Parse(query["per_page"] ?? "30");
                var items = Comments.Skip((page - 1) * size).Take(size)
                    .Select(c => gitHub ? (JsonNode)new JsonObject { ["id"] = c.Id, ["body"] = c.Body } : new JsonObject { ["id"] = c.Id, ["body"] = c.Body, ["system"] = false });
                return Json(new JsonArray([.. items]));
            }

            if (Refuse)
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!["body"]!.GetValue<string>();
            if (request.Method == HttpMethod.Post)
            {
                Add(body);
                return Json(new JsonObject { ["id"] = _next - 1, ["body"] = body, ["html_url"] = $"https://github.test/c/{_next - 1}" }, HttpStatusCode.Created);
            }

            if (request.Method == (gitHub ? HttpMethod.Patch : HttpMethod.Put))
            {
                var id = long.Parse(url.Segments[^1]);
                var index = Comments.FindIndex(c => c.Id == id);
                if (index < 0)
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                Comments[index] = (id, body);
                return Json(new JsonObject { ["id"] = id, ["body"] = body, ["html_url"] = $"https://github.test/c/{id}" });
            }

            return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
        }

        private static HttpResponseMessage Json(JsonNode node, HttpStatusCode status = HttpStatusCode.OK) =>
            new(status) { Content = new StringContent(node.ToJsonString(), Encoding.UTF8, "application/json") };
    }
}
