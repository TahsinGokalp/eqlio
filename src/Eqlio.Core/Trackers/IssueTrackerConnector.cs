using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Network;

namespace Eqlio.Core.Trackers;

/// <summary>What a connector needs to reach a project in its tracker; the token is in plain text, in memory only.</summary>
/// <param name="BaseUrl">The service's address; for the public services their default when none was entered.</param>
public sealed record TrackerConnection(
    IssueTrackerKind Kind, Uri BaseUrl, string Target, string? UserName, string Token, string? IssueType);

/// <summary>An issue as it was opened in the tracker.</summary>
/// <param name="Id">What the tracker's API calls it by (<see cref="IssueTrackerLink.ExternalId"/>).</param>
/// <param name="Url">Its page in the tracker.</param>
/// <param name="Warning">
/// What went wrong after the issue was opened (the screenshot could not be attached), in English; the issue is not
/// opened again for it.
/// </param>
public sealed record ExternalTicket(string Id, string Url, string? Warning = null);

/// <summary>A file attached to an issue: the element's screenshot.</summary>
public sealed record TrackerAttachment(string FileName, string ContentType, byte[] Content);

/// <summary>An issue to open: its text, labels and the tracker's person to assign it to.</summary>
public sealed record TrackerTicket(
    TicketContent Content, IReadOnlyList<string> Labels, string? Assignee, TrackerAttachment? Screenshot)
{
    public string Title => Content.Title;
}

/// <summary>
/// Opens issues in one kind of tracker and tells it when they are fixed. Every request goes through
/// <see cref="TrackerHttp"/>, which checks the address against the internal network; a failure is a
/// <see cref="TrackerException"/> that says whether a later attempt may succeed.
/// </summary>
public interface IIssueTrackerConnector
{
    IssueTrackerKind Kind { get; }

    /// <summary>Whether the screenshot can be attached; GitHub's API takes no uploads.</summary>
    bool SupportsAttachments { get; }

    /// <summary>Checks that the token can reach the project; returns the project's name as the tracker shows it.</summary>
    Task<string> TestAsync(TrackerConnection connection, CancellationToken cancellationToken);

    Task<ExternalTicket> CreateAsync(TrackerConnection connection, TrackerTicket ticket, CancellationToken cancellationToken);

    /// <summary>Adds a comment, written as plain text.</summary>
    Task CommentAsync(TrackerConnection connection, string id, string text, CancellationToken cancellationToken);

    /// <summary>Adds a comment and closes the issue (moves it to a done state).</summary>
    Task CloseAsync(TrackerConnection connection, string id, string comment, CancellationToken cancellationToken);

    /// <summary>Whether the issue is closed (in a done state) in the tracker.</summary>
    Task<bool> IsClosedAsync(TrackerConnection connection, string id, CancellationToken cancellationToken);
}

/// <summary>A request to a tracker failed.</summary>
/// <param name="Retry">Whether a later attempt may succeed: no answer, a server error or a rate limit.</param>
/// <param name="RetryAfter">How long the tracker asked to wait, when it said.</param>
public sealed class TrackerException(string message, bool retry, int? status = null, TimeSpan? retryAfter = null) : Exception(message)
{
    public bool Retry { get; } = retry;

    public int? Status { get; } = status;

    public TimeSpan? RetryAfter { get; } = retryAfter;
}

/// <summary>A tracker's answer.</summary>
public sealed record TrackerResponse(int Status, string Body, HttpResponseHeaders Headers)
{
    public bool Succeeded => Status is >= 200 and < 300;

    public JsonNode Json() =>
        (Body.Length == 0 ? null : JsonNode.Parse(Body)) ?? throw new TrackerException("The tracker's answer was empty.", false, Status);
}

/// <summary>
/// Sends requests to trackers. The address must pass the same internal-network check as scanned sites
/// (<see cref="ScanTargetPolicy"/>, <c>Scanner:AllowedPrivateTargets</c>): a self-hosted tracker on the internal network
/// must be listed there. Plain http is used only for such a listed host. Redirects are not followed, so the token is never
/// sent on to another address; nothing of the request (its headers hold the token) goes into an error.
/// </summary>
public sealed class TrackerHttp(ScanTargetPolicy policy)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private const int MaxAnswerLength = 2 * 1024 * 1024;

    public ScanTargetPolicy Policy => policy;

    /// <summary>Checks a tracker's address as a request would, without sending anything.</summary>
    /// <returns>Null when it may be used, otherwise why not, in English.</returns>
    public async Task<string?> CheckAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (SchemeProblem(uri) is { } scheme)
        {
            return scheme;
        }

        var decision = await policy.CheckUrlAsync(uri.AbsoluteUri, cancellationToken);
        return decision.Allowed ? null : Refusal(decision);
    }

    private string? SchemeProblem(Uri uri)
    {
        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return null;
        }

        // The token travels in the clear over http; only to an internal host the installation lists.
        var host = uri.IdnHost;
        return uri.Scheme == Uri.UriSchemeHttp && !policy.AllowInternal && policy.IsAllowed(host, IPAddress.TryParse(host, out var literal) ? literal : null)
            ? null
            : "Use an https address; plain http is used only for an internal host listed in " + ScanTargetPolicy.ConfigurationKey + ".";
    }

    private static string Refusal(TargetDecision decision) => decision.Problem?.Code switch
    {
        Scans.ScanProblemCode.PrivateAddress or Scans.ScanProblemCode.LocalHost =>
            $"{decision.Host} is on the internal network. A self-hosted tracker there is reached only when it is listed in {ScanTargetPolicy.ConfigurationKey}.",
        Scans.ScanProblemCode.HostNotFound => $"The host name {decision.Host} could not be found.",
        _ => decision.Reason ?? "The address cannot be used.",
    };

    /// <summary>Sends a request and reads the answer; throws a <see cref="TrackerException"/> when there is none.</summary>
    public async Task<TrackerResponse> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri ?? throw new ArgumentException("The request has no address.", nameof(request));
        if (SchemeProblem(uri) is { } scheme)
        {
            throw new TrackerException(scheme, false);
        }

        var decision = await policy.CheckUrlAsync(uri.AbsoluteUri, cancellationToken);
        if (!decision.Allowed)
        {
            throw new TrackerException("Address refused: " + Refusal(decision), false);
        }

        using var handler = GuardedHttp.CreateHandler(policy, decision, uri);
        using var client = new HttpClient(handler) { Timeout = Timeout };
        request.Headers.UserAgent.ParseAdd("Eqlio-IssueTracker/1");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var body = await ReadAsync(response, cancellationToken);
            return new TrackerResponse((int)response.StatusCode, body, response.Headers);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TrackerException($"No answer within {Timeout.TotalSeconds:0} seconds.", true);
        }
        catch (HttpRequestException exception)
        {
            throw new TrackerException("Could not connect: " + GuardedHttp.Describe(exception), true);
        }
    }

    private static async Task<string> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[MaxAnswerLength + 1];
        var read = 0;
        int count;
        while (read < buffer.Length && (count = await stream.ReadAsync(buffer.AsMemory(read), cancellationToken)) > 0)
        {
            read += count;
        }

        if (read > MaxAnswerLength)
        {
            throw new TrackerException("The tracker's answer was too long.", false, (int)response.StatusCode);
        }

        return Encoding.UTF8.GetString(buffer, 0, read);
    }

    /// <summary>Throws for an answer that is not a success, with the tracker's own message when it gave one.</summary>
    /// <param name="action">What was being done, for example <c>opening the issue</c>.</param>
    public static TrackerResponse Ensure(TrackerResponse response, string action)
    {
        if (response.Succeeded)
        {
            return response;
        }

        var status = response.Status;
        var limited = status == 429 || (status == 403 && IsRateLimited(response.Headers));
        var retry = limited || status is >= 500 or 408;
        var reason = status switch
        {
            401 => "the token was not accepted (401)",
            403 when limited => "the rate limit was reached (403)",
            403 => "the token may not do this (403)",
            404 => "the project or issue was not found, or the token cannot see it (404)",
            429 => "the rate limit was reached (429)",
            >= 300 and < 400 => $"the tracker answered {status}, a redirect, which is not followed; check the address",
            _ => $"the tracker answered {status}",
        };
        var message = Message(response.Body);
        throw new TrackerException(
            $"Failed {action}: {reason}." + (message is null ? string.Empty : " " + message),
            retry,
            status,
            RetryAfter(response.Headers));
    }

    private static bool IsRateLimited(HttpResponseHeaders headers) =>
        (headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.FirstOrDefault() == "0") ||
        headers.RetryAfter is not null;

    private static TimeSpan? RetryAfter(HttpResponseHeaders headers)
    {
        if (headers.RetryAfter?.Delta is { } delta)
        {
            return delta;
        }

        if (headers.RetryAfter?.Date is { } date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        if (headers.TryGetValues("x-ratelimit-reset", out var reset) &&
            long.TryParse(reset.FirstOrDefault(), out var seconds) && seconds > 1_000_000_000)
        {
            var wait = DateTimeOffset.FromUnixTimeSeconds(seconds) - DateTimeOffset.UtcNow;
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }

    /// <summary>The tracker's own message in an error answer (GitHub, GitLab, Jira, Azure DevOps), shortened.</summary>
    public static string? Message(string body)
    {
        if (body.Length == 0)
        {
            return null;
        }

        string? text = null;
        try
        {
            var json = JsonNode.Parse(body);
            if (json is JsonObject root)
            {
                text = Text(root["message"]) ?? Text(root["error_description"]) ?? Text(root["error"]);
                if (text is null && root["errorMessages"] is JsonArray messages && messages.Count > 0)
                {
                    text = string.Join(" ", messages.Select(Text).Where(m => m is not null));
                }

                if (string.IsNullOrEmpty(text) && root["errors"] is JsonObject fields && fields.Count > 0)
                {
                    text = string.Join(" ", fields.Select(f => $"{f.Key}: {Text(f.Value)}"));
                }

                if (text is null && root["errors"] is JsonArray errors && errors.Count > 0)
                {
                    text = string.Join(" ", errors.Select(e => Text(e is JsonObject o ? o["message"] : e)).Where(m => m is not null));
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length > 200 ? text[..200] + "…" : text;
    }

    private static string? Text(JsonNode? node) => node switch
    {
        JsonValue value when value.TryGetValue<string>(out var text) => text,
        JsonObject obj => obj.ToJsonString(),
        JsonArray array => string.Join(" ", array.Select(Text)),
        _ => null,
    };

    /// <summary>A JSON body for a request.</summary>
    public static StringContent JsonBody(JsonNode body, string mediaType = "application/json") =>
        new(body.ToJsonString(), Encoding.UTF8, mediaType);
}

/// <summary>The connectors by kind.</summary>
public sealed class IssueTrackerConnectors(IEnumerable<IIssueTrackerConnector> connectors)
{
    private readonly Dictionary<IssueTrackerKind, IIssueTrackerConnector> byKind = connectors.ToDictionary(c => c.Kind);

    public IIssueTrackerConnector For(IssueTrackerKind kind) =>
        byKind.TryGetValue(kind, out var connector) ? connector : throw new InvalidOperationException($"No connector for {kind}.");
}
