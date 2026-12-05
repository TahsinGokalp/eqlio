using System.Net;
using System.Text;
using System.Text.Json;
using Eqlio.Cli;

namespace Eqlio.Tests.Cli;

/// <summary><c>eqlio scan --server</c> against a fake server that answers as the API does.</summary>
public sealed class CliServerTests
{
    private static readonly Guid ProjectId = Guid.Parse("0193b0e0-0000-7000-8000-000000000001");
    private static readonly Guid ScanId = Guid.Parse("0193b0e1-0000-7000-8000-000000000002");

    [Fact]
    public async Task A_server_scan_matches_the_baseline_by_the_fingerprint_the_server_sends()
    {
        var baseline = Path.Combine(Path.GetTempPath(), $"eqlio-server-baseline-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(baseline, """
                {"format":"eqlio-baseline","version":1,"issues":[{"fingerprint":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","ruleId":"color-contrast","impact":"serious"},
                {"fingerprint":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb","ruleId":"image-alt","impact":"critical"}]}
                """);
            string[] args = ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString(), "--poll-seconds", "0.1", "--baseline", baseline, "-q"];
            var run = await CliRun.RunAsync(args, variables: new() { ["EQLIO_TOKEN"] = "eqlio_secret" }, server: new FakeServer());

            Assert.Equal(CliApp.Clean, run.Code);
            Assert.Contains("0 new failures, 1 known, 1 listed in the baseline not found", run.Out, StringComparison.Ordinal);

            await File.WriteAllTextAsync(baseline, """{"format":"eqlio-baseline","version":1,"issues":[]}""");
            var fresh = await CliRun.RunAsync(args, variables: new() { ["EQLIO_TOKEN"] = "eqlio_secret" }, server: new FakeServer());
            Assert.Equal(CliApp.ThresholdExceeded, fresh.Code);
        }
        finally
        {
            File.Delete(baseline);
        }
    }

    [Fact]
    public async Task A_server_scan_is_started_with_the_token_waited_for_and_its_issues_downloaded()
    {
        var server = new FakeServer();
        var run = await CliRun.RunAsync(
            ["scan", "https://site.example/pricing", "--server", "https://eqlio.example", "--project", ProjectId.ToString(),
             "--poll-seconds", "0.1", "--fail-on", "serious", "--json", "-"],
            variables: new() { ["EQLIO_TOKEN"] = "eqlio_secret" },
            server: server);

        Assert.Equal(CliApp.ThresholdExceeded, run.Code);
        Assert.All(server.Requests, request => Assert.Equal("Bearer eqlio_secret", request.Authorization));
        Assert.Equal($"POST /api/projects/{ProjectId}/scans", server.Requests[0].Line);
        Assert.Equal("""{"url":"https://site.example/pricing","mode":"page"}""", server.Requests[0].Body);
        Assert.Equal(3, server.Requests.Count(r => r.Line == $"GET /api/scans/{ScanId}"));
        Assert.Contains(server.Requests, r => r.Line == $"GET /api/scans/{ScanId}/issue-groups/export?format=json&kind=violation&lang=en");
        Assert.Contains(server.Requests, r => r.Line == $"GET /api/scans/{ScanId}/issue-groups/export?format=json&kind=needsReview&lang=en");

        using var document = JsonDocument.Parse(run.Out);
        var root = document.RootElement;
        Assert.Equal("server", root.GetProperty("source").GetString());
        Assert.Equal(ScanId, root.GetProperty("scanId").GetGuid());
        Assert.Equal("completed", root.GetProperty("scanStatus").GetString());
        Assert.Equal(1, root.GetProperty("summary").GetProperty("failures").GetInt32());
        Assert.Equal(1, root.GetProperty("summary").GetProperty("needsReview").GetInt32());
        Assert.Equal(2, root.GetProperty("summary").GetProperty("pagesChecked").GetInt32());
        Assert.Contains("Scan: " + ScanId + " (completed)", run.Err, StringComparison.Ordinal);
        Assert.DoesNotContain("eqlio_secret", run.Out + run.Err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_scan_below_the_threshold_exits_with_0_and_options_the_server_decides_are_named()
    {
        var server = new FakeServer();
        var run = await CliRun.RunAsync(
            ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString(), "--poll-seconds", "0.1",
             "--fail-on", "critical", "--wcag", "2.1", "--token-env", "CI_EQLIO"],
            variables: new() { ["CI_EQLIO"] = "eqlio_other" },
            server: server);

        Assert.Equal(CliApp.Clean, run.Code);
        Assert.Equal("""{"url":null,"mode":null}""", server.Requests[0].Body);
        Assert.Equal("Bearer eqlio_other", server.Requests[0].Authorization);
        Assert.Contains("these options are not used: --wcag", run.Err, StringComparison.Ordinal);
        Assert.Contains("Result: passed", run.Out, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failed_scan_a_refused_token_and_a_missing_token_exit_with_2()
    {
        var failed = await CliRun.RunAsync(
            ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString(), "--poll-seconds", "0.1"],
            variables: new() { ["EQLIO_TOKEN"] = "eqlio_secret" },
            server: new FakeServer { FinalStatus = "failed" });
        Assert.Equal(CliApp.Error, failed.Code);
        Assert.Contains("The scan ended as failed: The page did not answer.", failed.Err, StringComparison.Ordinal);

        var refused = await CliRun.RunAsync(
            ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString()],
            variables: new() { ["EQLIO_TOKEN"] = "eqlio_wrong" },
            server: new FakeServer { Unauthorized = true });
        Assert.Equal(CliApp.Error, refused.Code);
        Assert.Contains("did not accept the API token", refused.Err, StringComparison.Ordinal);

        var missing = await CliRun.RunAsync(
            ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString()], server: new FakeServer());
        Assert.Equal(CliApp.Error, missing.Code);
        Assert.Contains("EQLIO_TOKEN", missing.Err, StringComparison.Ordinal);

        var onCommandLine = await CliRun.RunAsync(
            ["scan", "--server", "https://eqlio.example", "--project", ProjectId.ToString(), "--token", "eqlio_secret"]);
        Assert.Equal(CliApp.Error, onCommandLine.Code);
        Assert.Contains("environment variable", onCommandLine.Err, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_language_has_the_english_texts()
    {
        var all = CliTexts.Keys().ToDictionary(pair => pair.Language, pair => pair.Keys.Order().ToList());
        Assert.Equal(Eqlio.Core.Localization.InterfaceLanguages.All.Order(), all.Keys.Order());
        Assert.All(all.Values, keys => Assert.Equal(all["en"], keys));
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        private int _polls;

        public List<(string Line, string? Authorization, string? Body)> Requests { get; } = [];

        public string FinalStatus { get; init; } = "completed";

        public bool Unauthorized { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            var line = $"{request.Method} {request.RequestUri!.PathAndQuery}";
            Requests.Add((line, request.Headers.Authorization?.ToString(), body));
            if (Unauthorized)
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }

            if (line == $"POST /api/projects/{ProjectId}/scans")
            {
                return Json(Summary("pending", 0), HttpStatusCode.Created);
            }

            if (line == $"GET /api/scans/{ScanId}")
            {
                _polls++;
                var status = _polls switch { 1 => "pending", 2 => "running", _ => FinalStatus };
                return Json($$"""{"summary":{{Summary(status, _polls)}},"engineVersion":"4.14.0","viewports":["desktop"],"checkedPageCount":2}""");
            }

            if (line.StartsWith($"GET /api/scans/{ScanId}/issue-groups/export?format=json&kind=violation", StringComparison.Ordinal))
            {
                return Json("""
                    {"format":"eqlio-issues","version":1,"total":1,"issues":[{"id":101,"kind":"violation","ruleId":"color-contrast","impact":"serious",
                    "help":"Elements must meet minimum color contrast ratio thresholds","helpUrl":null,"bestPractice":false,
                    "criteria":[{"number":"1.4.3","name":"Contrast (Minimum)","level":"AA","version":"2.0"}],"viewports":["desktop"],
                    "occurrenceCount":3,"pages":["https://site.example/","https://site.example/pricing"],"status":"open",
                    "example":{"pageUrl":"https://site.example/","selector":".note","html":"<p class=\"note\">"},"pageCount":2,
                    "fingerprint":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}]}
                    """);
            }

            if (line.StartsWith($"GET /api/scans/{ScanId}/issue-groups/export?format=json&kind=needsReview", StringComparison.Ordinal))
            {
                return Json("""
                    {"issues":[{"kind":"needsReview","ruleId":"color-contrast","impact":"serious","help":"Elements must meet minimum color contrast ratio thresholds",
                    "bestPractice":false,"criteria":[],"viewports":["desktop"],"occurrenceCount":1,"pages":["https://site.example/"],"example":null}]}
                    """);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static string Summary(string status, int done) =>
            $$"""
            {"id":"{{ScanId}}","projectId":"{{ProjectId}}","projectName":"Site","url":"https://site.example/","mode":"site","status":"{{status}}",
            "error":null,"problem":{{(status == "failed" ? """{"code":"noResponse"}""" : "null")}},"issueCount":0,"needsReviewCount":0,
            "pageCount":2,"pagesDone":{{Math.Min(done, 2)}},"limitReached":false,"cancelRequested":false,"createdAt":"2026-12-05T04:00:00+00:00"}
            """;

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
            new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
