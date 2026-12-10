using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Tests.Ai;

/// <summary>
/// Answers in place of AI providers: the chat completions API under any address, and the Messages API under paths
/// starting with <c>/v1/messages</c>. It records every request, checks the key each protocol sends, and can be told
/// to fail, to be slow, or to echo the key in an error. A request with <c>"stream": true</c> is answered with
/// server-sent events in the shape of each protocol, unless its host ignores streaming.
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

    /// <summary>The text of each answer; by default the protocol and the model, such as <c>openai:model-a</c>.</summary>
    public Func<RecordedRequest, string>? Answer { get; set; }

    /// <summary>
    /// Tool calls to answer with instead of text, in the shape of each protocol; text is answered while it returns
    /// null or nothing.
    /// </summary>
    public Func<RecordedRequest, IReadOnlyList<(string Name, JsonObject Arguments)>?>? Tools { get; set; }

    /// <summary>Hosts that answer in one piece even when asked to stream, as some servers do.</summary>
    public ConcurrentDictionary<string, bool> IgnoreStream { get; } = new();

    /// <summary>
    /// Models that, like OpenAI's reasoning models, refuse <c>max_tokens</c> on the chat completions API and want
    /// <c>max_completion_tokens</c>.
    /// </summary>
    public ConcurrentDictionary<string, bool> RefuseMaxTokens { get; } = new();

    /// <summary>Break the connection after the first piece of a stream.</summary>
    public bool BreakStream { get; set; }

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
        var recorded = new RecordedRequest(request.Method, request.RequestUri!, headers, body);
        Requests.Enqueue(recorded);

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
            if (!anthropic && model is not null && RefuseMaxTokens.ContainsKey(model) && body?["max_tokens"] is not null)
            {
                return Json(HttpStatusCode.BadRequest, new JsonObject
                {
                    ["error"] = new JsonObject
                    {
                        ["message"] = "Unsupported parameter: 'max_tokens' is not supported with this model. Use 'max_completion_tokens' instead.",
                        ["type"] = "invalid_request_error",
                        ["param"] = "max_tokens",
                        ["code"] = "unsupported_parameter",
                    },
                });
            }

            var stream = body?["stream"]?.GetValue<bool>() == true && !IgnoreStream.ContainsKey(uri.Host);
            if (Tools?.Invoke(recorded) is { Count: > 0 } calls)
            {
                return ToolCalls(calls, anthropic, stream);
            }

            var text = Answer?.Invoke(recorded) ?? $"{(anthropic ? "anthropic" : "openai")}:{model}";
            if (stream)
            {
                return Events(Pieces(text).Select(piece => anthropic
                    ? new JsonObject
                    {
                        ["type"] = "content_block_delta",
                        ["index"] = 0,
                        ["delta"] = new JsonObject { ["type"] = "text_delta", ["text"] = piece },
                    }
                    : new JsonObject
                    {
                        ["choices"] = new JsonArray(new JsonObject { ["index"] = 0, ["delta"] = new JsonObject { ["content"] = piece } }),
                    }),
                    anthropic);
            }

            if (anthropic)
            {
                return Json(HttpStatusCode.OK, new JsonObject
                {
                    ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
                    ["usage"] = new JsonObject { ["input_tokens"] = 11, ["output_tokens"] = 7 },
                });
            }

            if (uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, new JsonObject
                {
                    ["choices"] = new JsonArray(new JsonObject
                    {
                        ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = text },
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

    private static HttpResponseMessage ToolCalls(IReadOnlyList<(string Name, JsonObject Arguments)> calls, bool anthropic, bool stream)
    {
        var list = calls.Select((call, index) => (Id: $"call_{Guid.NewGuid():N}", call.Name, Json: call.Arguments.ToJsonString(), Index: index)).ToList();
        if (!stream)
        {
            return anthropic
                ? Json(HttpStatusCode.OK, new JsonObject
                {
                    ["content"] = new JsonArray([.. list.Select(call => (JsonNode)new JsonObject
                    {
                        ["type"] = "tool_use",
                        ["id"] = call.Id,
                        ["name"] = call.Name,
                        ["input"] = JsonNode.Parse(call.Json),
                    })]),
                    ["stop_reason"] = "tool_use",
                    ["usage"] = new JsonObject { ["input_tokens"] = 11, ["output_tokens"] = 7 },
                })
                : Json(HttpStatusCode.OK, new JsonObject
                {
                    ["choices"] = new JsonArray(new JsonObject
                    {
                        ["message"] = new JsonObject
                        {
                            ["role"] = "assistant",
                            ["content"] = null,
                            ["tool_calls"] = new JsonArray([.. list.Select(call => (JsonNode)new JsonObject
                            {
                                ["id"] = call.Id,
                                ["type"] = "function",
                                ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.Json },
                            })]),
                        },
                    }),
                    ["usage"] = new JsonObject { ["prompt_tokens"] = 13, ["completion_tokens"] = 5 },
                });
        }

        var events = new List<string>();
        if (anthropic)
        {
            events.Add("event: message_start\ndata: {\"type\":\"message_start\",\"message\":{\"usage\":{\"input_tokens\":11,\"output_tokens\":1}}}\n\n");
            foreach (var call in list)
            {
                events.Add($"data: {new JsonObject { ["type"] = "content_block_start", ["index"] = call.Index, ["content_block"] = new JsonObject { ["type"] = "tool_use", ["id"] = call.Id, ["name"] = call.Name, ["input"] = new JsonObject() } }.ToJsonString()}\n\n");
                foreach (var piece in Pieces(call.Json))
                {
                    events.Add($"data: {new JsonObject { ["type"] = "content_block_delta", ["index"] = call.Index, ["delta"] = new JsonObject { ["type"] = "input_json_delta", ["partial_json"] = piece } }.ToJsonString()}\n\n");
                }

                events.Add($"data: {{\"type\":\"content_block_stop\",\"index\":{call.Index}}}\n\n");
            }

            events.Add("event: message_delta\ndata: {\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"tool_use\"},\"usage\":{\"output_tokens\":7}}\n\nevent: message_stop\ndata: {\"type\":\"message_stop\"}\n\n");
        }
        else
        {
            foreach (var call in list)
            {
                events.Add($"data: {new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["index"] = 0, ["delta"] = new JsonObject { ["tool_calls"] = new JsonArray(new JsonObject { ["index"] = call.Index, ["id"] = call.Id, ["type"] = "function", ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = string.Empty } }) } }) }.ToJsonString()}\n\n");
                foreach (var piece in Pieces(call.Json))
                {
                    events.Add($"data: {new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["index"] = 0, ["delta"] = new JsonObject { ["tool_calls"] = new JsonArray(new JsonObject { ["index"] = call.Index, ["function"] = new JsonObject { ["arguments"] = piece } }) } }) }.ToJsonString()}\n\n");
                }
            }

            events.Add("data: {\"choices\":[{\"index\":0,\"delta\":{},\"finish_reason\":\"tool_calls\"}]}\n\ndata: {\"choices\":[],\"usage\":{\"prompt_tokens\":13,\"completion_tokens\":5}}\n\ndata: [DONE]\n\n");
        }

        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(string.Concat(events)) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
        return response;
    }

    /// <summary>The text in three pieces, or fewer when it is short.</summary>
    private static IEnumerable<string> Pieces(string text)
    {
        var size = Math.Max(1, (text.Length + 2) / 3);
        for (var start = 0; start < text.Length; start += size)
        {
            yield return text.Substring(start, Math.Min(size, text.Length - start));
        }
    }

    private HttpResponseMessage Events(IEnumerable<JsonObject> pieces, bool anthropic)
    {
        var events = new List<string>();
        if (anthropic)
        {
            events.Add("event: message_start\ndata: {\"type\":\"message_start\",\"message\":{\"usage\":{\"input_tokens\":11,\"output_tokens\":1}}}\n\n");
        }

        events.AddRange(pieces.Select(piece => $"data: {piece.ToJsonString()}\n\n"));
        events.Add(anthropic
            ? "event: message_delta\ndata: {\"type\":\"message_delta\",\"usage\":{\"output_tokens\":7}}\n\nevent: message_stop\ndata: {\"type\":\"message_stop\"}\n\n"
            : "data: {\"choices\":[],\"usage\":{\"prompt_tokens\":13,\"completion_tokens\":5}}\n\ndata: [DONE]\n\n");

        var bytes = Encoding.UTF8.GetBytes(string.Concat(events));
        Stream content = BreakStream
            ? new BrokenStream(Encoding.UTF8.GetBytes(string.Concat(events.Take(anthropic ? 2 : 1))))
            : new MemoryStream(bytes);
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(content) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
        return response;
    }

    /// <summary>Reads its bytes, then fails as a dropped connection does.</summary>
    private sealed class BrokenStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = base.Read(buffer, offset, count);
            return read > 0 ? read : throw new IOException("The connection was reset.");
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = base.Read(buffer.Span);
            return read > 0 ? ValueTask.FromResult(read) : ValueTask.FromException<int>(new IOException("The connection was reset."));
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode body) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(FakeAiProvider provider) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            provider.AnswerAsync(request, cancellationToken);
    }
}
