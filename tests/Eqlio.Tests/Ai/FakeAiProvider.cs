using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Tests.Ai;

/// <summary>
/// Answers in place of AI providers: the chat completions API under any address, and the Messages API under paths
/// starting with <c>/v1/messages</c>. It records every request, checks the key each protocol sends, and can be told
/// to fail, to be slow, or to echo the key in an error.
/// </summary>
public sealed class FakeAiProvider
{
    public ConcurrentQueue<RecordedRequest> Requests { get; } = new();

    /// <summary>Keys accepted, by host. A request to a host not listed needs no key.</summary>
    public ConcurrentDictionary<string, string> Keys { get; } = new();

    /// <summary>Status codes answered, one per request, before answering normally.</summary>
    public ConcurrentQueue<HttpStatusCode> Failures { get; } = new();

    /// <summary>How long each answer takes.</summary>
    public TimeSpan Delay { get; set; }

    /// <summary>Hosts that have no model list (404), as some servers do.</summary>
    public ConcurrentDictionary<string, bool> NoModelList { get; } = new();

    public int InFlight => inFlight;

    public int MaxInFlight => maxInFlight;

    private int inFlight;
    private int maxInFlight;

    public HttpMessageHandler Handler() => new FakeHandler(this);

    public record RecordedRequest(HttpMethod Method, Uri Uri, Dictionary<string, string> Headers, JsonNode? Body);

    private async Task<HttpResponseMessage> AnswerAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
        var headers = request.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => string.Join(",", h.Value));
        Requests.Enqueue(new RecordedRequest(request.Method, request.RequestUri!, headers, body));

        var now = Interlocked.Increment(ref inFlight);
        int seen;
        while (now > (seen = maxInFlight) && Interlocked.CompareExchange(ref maxInFlight, now, seen) != seen)
        {
        }

        try
        {
            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            var uri = request.RequestUri!;
            var anthropic = uri.AbsolutePath.StartsWith("/v1/messages", StringComparison.Ordinal)
                || uri.AbsolutePath == "/v1/models" && headers.ContainsKey("anthropic-version");
            var sentKey = anthropic
                ? headers.GetValueOrDefault("x-api-key")
                : headers.GetValueOrDefault("authorization")?.Replace("Bearer ", string.Empty, StringComparison.Ordinal);

            if (Keys.TryGetValue(uri.Host, out var expected) && sentKey != expected)
            {
                // Like some real services, the error repeats the key it was given.
                return Json(HttpStatusCode.Unauthorized, new JsonObject
                {
                    ["error"] = new JsonObject { ["message"] = $"Incorrect API key provided: {sentKey}" },
                });
            }

            if (Failures.TryDequeue(out var failure))
            {
                return Json(failure, new JsonObject { ["error"] = new JsonObject { ["message"] = "Try again later" } });
            }

            if (request.Method == HttpMethod.Get && uri.AbsolutePath.EndsWith("/models", StringComparison.Ordinal))
            {
                return NoModelList.ContainsKey(uri.Host)
                    ? new HttpResponseMessage(HttpStatusCode.NotFound)
                    : Json(HttpStatusCode.OK, new JsonObject
                    {
                        ["data"] = new JsonArray(new JsonObject { ["id"] = "model-b" }, new JsonObject { ["id"] = "model-a" }),
                    });
            }

            var model = body?["model"]?.GetValue<string>();
            if (anthropic)
            {
                return Json(HttpStatusCode.OK, new JsonObject
                {
                    ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = $"anthropic:{model}" }),
                    ["usage"] = new JsonObject { ["input_tokens"] = 11, ["output_tokens"] = 7 },
                });
            }

            if (uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, new JsonObject
                {
                    ["choices"] = new JsonArray(new JsonObject
                    {
                        ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = $"openai:{model}" },
                    }),
                    ["usage"] = new JsonObject { ["prompt_tokens"] = 13, ["completion_tokens"] = 5 },
                });
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
        finally
        {
            Interlocked.Decrement(ref inFlight);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode body) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(FakeAiProvider provider) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            provider.AnswerAsync(request, cancellationToken);
    }
}
