using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Scans;

namespace Eqlio.Cli;

/// <summary>A failure talking to the server that ends the command with exit code 2.</summary>
internal sealed class CliException(string message) : Exception(message);

/// <summary>
/// Starts a scan of a project on an Eqlio server with an API token, waits until it ends and downloads its issues
/// (<c>POST /api/projects/{id}/scans</c>, <c>GET /api/scans/{id}</c>, <c>GET /api/scans/{id}/issue-groups/export</c>).
/// </summary>
internal sealed class ServerScan(HttpClient http, TextWriter progress, bool quiet)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>A client for <paramref name="server"/> that sends <paramref name="token"/> as a Bearer token.</summary>
    public static HttpClient CreateClient(Uri server, string token, HttpMessageHandler? handler = null)
    {
        var client = handler is null ? new HttpClient() : new HttpClient(handler);
        client.BaseAddress = new Uri(server.GetLeftPart(UriPartial.Authority) + "/");
        client.Timeout = TimeSpan.FromSeconds(100);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("eqlio-cli", typeof(ServerScan).Assembly.GetName().Version?.ToString(3) ?? "0"));
        return client;
    }

    public async Task<CliReport> RunAsync(ScanCommandOptions options, CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        var request = new
        {
            url = options.Url?.AbsoluteUri,
            mode = options.Url is null ? null : options.Crawl ? "site" : "page",
        };
        using var start = await SendAsync(() => http.PostAsJsonAsync($"api/projects/{options.Project}/scans", request, Json, cancellationToken));
        var summary = await ReadAsync<ScanSummaryDto>(start, cancellationToken);
        if (!quiet)
        {
            progress.WriteLine($"Scan {summary.Id} queued on {http.BaseAddress} for {summary.Url}.");
        }

        var deadline = DateTimeOffset.UtcNow.AddMinutes(options.TimeoutMinutes);
        ScanDetailDto detail;
        var lastDone = -1;
        try
        {
            while (true)
            {
                using var response = await SendAsync(() => http.GetAsync($"api/scans/{summary.Id}", cancellationToken));
                detail = await ReadAsync<ScanDetailDto>(response, cancellationToken);
                var status = detail.Summary.Status;
                if (status is not (ScanStatus.Pending or ScanStatus.Running))
                {
                    break;
                }

                if (!quiet && detail.Summary.PagesDone != lastDone)
                {
                    lastDone = detail.Summary.PagesDone;
                    progress.WriteLine($"{status}: {detail.Summary.PagesDone} of {detail.Summary.PageCount} pages done.");
                }

                if (DateTimeOffset.UtcNow > deadline)
                {
                    throw new CliException(
                        $"The scan did not finish within {options.TimeoutMinutes} minutes; it goes on on the server (scan {summary.Id}). Use --timeout to wait longer.");
                }

                await Task.Delay(TimeSpan.FromSeconds(options.PollSeconds), cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Stopped with Ctrl+C: stop the scan on the server too, so it does not go on unseen.
            try
            {
                using var cancel = await http.PostAsync($"api/scans/{summary.Id}/cancel", null, CancellationToken.None);
                progress.WriteLine(cancel.IsSuccessStatusCode
                    ? $"Scan {summary.Id} was cancelled on the server."
                    : $"Scan {summary.Id} could not be cancelled on the server ({(int)cancel.StatusCode}).");
            }
            catch (HttpRequestException)
            {
                progress.WriteLine($"Scan {summary.Id} could not be cancelled on the server.");
            }

            throw;
        }

        if (detail.Summary.Status != ScanStatus.Completed)
        {
            var why = detail.Summary.Problem?.Message ?? detail.Summary.Error ?? "no reason was given";
            throw new CliException($"The scan ended as {detail.Summary.Status.ToString().ToLowerInvariant()}: {why}");
        }

        var issues = new List<CliIssue>();
        foreach (var kind in new[] { "violation", "needsReview" })
        {
            using var response = await SendAsync(() => http.GetAsync(
                $"api/scans/{summary.Id}/issue-groups/export?format=json&kind={kind}&lang={options.Language}", cancellationToken));
            var export = await ReadAsync<IssueExportDto>(response, cancellationToken);
            issues.AddRange(export.Issues.Select(issue => new CliIssue
            {
                Kind = issue.Kind,
                RuleId = issue.RuleId,
                Impact = issue.Impact,
                Help = Eqlio.Core.Rules.RuleTexts.Help(options.Language, issue.RuleId, issue.Help).Text,
                HelpUrl = issue.HelpUrl,
                BestPractice = issue.BestPractice,
                Criteria = [.. issue.Criteria.Select(c => new CliCriterion(c.Number, c.Name, c.Level))],
                Viewports = issue.Viewports,
                OccurrenceCount = issue.OccurrenceCount,
                Pages = issue.Pages,
                Example = issue.Example is { } example ? new CliExample(example.PageUrl, example.Selector, example.Html) : null,
                Fingerprint = issue.Fingerprint,
            }));
        }

        return new CliReport
        {
            Source = "server",
            Url = detail.Summary.Url,
            Server = http.BaseAddress!.AbsoluteUri,
            ProjectId = options.Project,
            ScanId = summary.Id,
            ScanStatus = detail.Summary.Status.ToString().ToLowerInvariant(),
            EngineVersion = detail.EngineVersion,
            Viewports = detail.Viewports,
            Language = options.Language,
            StartedAt = started,
            FinishedAt = DateTimeOffset.UtcNow,
            FailOn = options.FailOn,
            Failed = CliReport.Exceeds(issues, options.FailOn),
            Summary = CliReport.Summarize(
                issues, detail.CheckedPageCount, Math.Max(0, detail.Summary.PagesDone - detail.CheckedPageCount), detail.Summary.LimitReached),
            Issues = issues,
        };
    }

    private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (HttpRequestException exception)
        {
            throw new CliException($"The server could not be reached: {exception.Message}");
        }
        catch (TaskCanceledException exception) when (exception.InnerException is TimeoutException)
        {
            throw new CliException("The server did not answer in time.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var status = (int)response.StatusCode;
        var detail = await ProblemText(response);
        response.Dispose();
        throw new CliException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "The server did not accept the API token. Check the token and that it has not expired or been revoked.",
            HttpStatusCode.Forbidden => $"The API token may not do this (403){detail}. Starting a scan needs a token that can write, of a member or a higher role.",
            HttpStatusCode.NotFound => $"Not found (404){detail}. Check the server address and the project id.",
            HttpStatusCode.TooManyRequests => "The server limits requests with this token (429); try again later.",
            _ => $"The server answered {status}{detail}.",
        });
    }

    private static async Task<string> ProblemText(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDto>(Json);
            var errors = problem?.Errors is { Count: > 0 } list ? " " + string.Join(" ", list.SelectMany(pair => pair.Value)) : string.Empty;
            return problem?.Title is { Length: > 0 } title ? $": {title}{errors}" : errors;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            return string.Empty;
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken)
                ?? throw new CliException("The server sent an empty answer.");
        }
        catch (JsonException)
        {
            throw new CliException("The server's answer could not be read; is the address that of an Eqlio installation?");
        }
    }

    private sealed record ProblemDto(string? Title, Dictionary<string, string[]>? Errors);

    private sealed record ScanSummaryDto(
        Guid Id, string Url, ScanStatus Status, string? Error, ScanProblem? Problem, int PageCount, int PagesDone, bool LimitReached);

    private sealed record ScanDetailDto(ScanSummaryDto Summary, string? EngineVersion, IReadOnlyList<string> Viewports, int CheckedPageCount);

    private sealed record IssueExportDto(IReadOnlyList<ExportedIssue> Issues);

    private sealed record ExportedIssue(
        ScanIssueKind Kind,
        string RuleId,
        string Impact,
        string Help,
        string? HelpUrl,
        bool BestPractice,
        IReadOnlyList<ExportedCriterion> Criteria,
        IReadOnlyList<string> Viewports,
        int OccurrenceCount,
        IReadOnlyList<string> Pages,
        ExportedExample? Example,
        string? Fingerprint);

    private sealed record ExportedCriterion(string Number, string Name, string Level);

    private sealed record ExportedExample(string? PageUrl, string? Selector, string? Html);
}
