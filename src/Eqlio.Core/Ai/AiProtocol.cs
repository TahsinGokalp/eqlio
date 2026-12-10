using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Ai;

/// <summary>An image sent with a message, for models that can see images.</summary>
/// <param name="MediaType"><c>image/jpeg</c>, <c>image/png</c>, <c>image/gif</c> or <c>image/webp</c>.</param>
public record AiImage(string MediaType, byte[] Data);

/// <summary>A function the model may ask Eqlio to run; <see cref="Parameters"/> is a JSON schema of its arguments.</summary>
public record AiTool(string Name, string Description, JsonObject Parameters);

/// <summary>A model's request to run one of the tools it was given.</summary>
/// <param name="Id">The provider's id of the call, sent back with its result.</param>
public record AiToolCall(string Id, string Name, JsonObject Arguments);

/// <summary>The result of a tool call, as text.</summary>
public record AiToolResult(string CallId, string Content);

/// <summary>
/// A message of a conversation; <see cref="Role"/> is <c>user</c> or <c>assistant</c>. A user message may carry
/// images, which are sent before its text. An assistant message may carry the tool calls it made, and the user message
/// after it their results.
/// </summary>
public record AiMessage(
    string Role,
    string Content,
    IReadOnlyList<AiImage>? Images = null,
    IReadOnlyList<AiToolCall>? ToolCalls = null,
    IReadOnlyList<AiToolResult>? ToolResults = null)
{
    public static AiMessage User(string content) => new("user", content);

    public static AiMessage User(string content, IReadOnlyList<AiImage> images) => new("user", content, images);

    public static AiMessage Assistant(string content) => new("assistant", content);

    /// <summary>The model's turn that asked for tools, with any text it wrote before asking.</summary>
    public static AiMessage AssistantCalls(string content, IReadOnlyList<AiToolCall> calls) => new("assistant", content, ToolCalls: calls);

    /// <summary>The results of the tools the model asked for, in the order it asked.</summary>
    public static AiMessage Results(IReadOnlyList<AiToolResult> results) => new("user", string.Empty, ToolResults: results);
}

/// <summary>What to ask: the instructions, the conversation, the longest answer wanted and the tools offered.</summary>
/// <param name="RequireTool">
/// Ask the model to call at least one of the tools, where the API is known to take it: the Messages API and OpenAI's
/// own; other chat completions servers do not all know the field, so it is not sent to them.
/// </param>
public record AiPrompt(
    string? System, IReadOnlyList<AiMessage> Messages, int MaxTokens = 1024, IReadOnlyList<AiTool>? Tools = null, bool RequireTool = false);

/// <summary>A model's answer, the tools it asked for, and the tokens the provider counted, when it says.</summary>
public record AiCompletion(string Text, int? InputTokens, int? OutputTokens, IReadOnlyList<AiToolCall>? ToolCalls = null);

/// <summary>Where to send a request and the key to send with it.</summary>
public record AiEndpoint(string BaseUrl, string? ApiKey);

/// <summary>A provider answered with an error, or with something that is not an answer.</summary>
public sealed class AiProviderException(string message, bool transient, TimeSpan? retryAfter = null)
    : Exception(message)
{
    /// <summary>The same request may succeed later (rate limit, overload, server error).</summary>
    public bool Transient { get; } = transient;

    public TimeSpan? RetryAfter { get; } = retryAfter;

    /// <summary>The HTTP status of the error answer, when there was one.</summary>
    public int? Status { get; init; }
}

/// <summary>One provider API: how to ask a model and how to list the models.</summary>
public abstract class AiProtocol
{
    public static AiProtocol For(AiProviderKind kind) => kind switch
    {
        AiProviderKind.Anthropic => Anthropic.Instance,
        _ => OpenAiCompatible.Instance,
    };

    public abstract Task<AiCompletion> CompleteAsync(
        HttpClient http, AiEndpoint endpoint, string model, AiPrompt prompt, CancellationToken cancellationToken);

    public abstract Task<IReadOnlyList<string>> ListModelsAsync(
        HttpClient http, AiEndpoint endpoint, CancellationToken cancellationToken);

    /// <summary>
    /// Asks a model for a streamed answer and hands each piece of text to <paramref name="onText"/> as it arrives.
    /// A server that answers in one piece instead (some ignore the request to stream) is read as usual.
    /// </summary>
    public abstract Task<AiCompletion> StreamAsync(
        HttpClient http,
        AiEndpoint endpoint,
        string model,
        AiPrompt prompt,
        Func<string, Task> onText,
        CancellationToken cancellationToken);

    protected static string Url(AiEndpoint endpoint, string path) => endpoint.BaseUrl.TrimEnd('/') + path;

    protected static async Task<JsonNode> SendAsync(HttpClient http, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        ThrowIfFailed(response, body);
        return ParseJson(body);
    }

    private static void ThrowIfFailed(HttpResponseMessage response, string body)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var status = (int)response.StatusCode;
        var transient = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
            || status >= 500;
        throw new AiProviderException($"HTTP {status}: {ErrorText(body)}", transient, RetryAfter(response.Headers)) { Status = status };
    }

    private static JsonNode ParseJson(string body)
    {
        try
        {
            return JsonNode.Parse(body) ?? throw new AiProviderException("The answer was empty.", transient: false);
        }
        catch (JsonException)
        {
            throw new AiProviderException("The answer was not JSON.", transient: false);
        }
    }

    /// <summary>
    /// Sends a request for a stream of server-sent events and hands the data of each event to
    /// <paramref name="onEvent"/>. A JSON answer instead of a stream is parsed and handed to <paramref name="onJson"/>.
    /// </summary>
    protected static async Task StreamEventsAsync(
        HttpClient http,
        HttpRequestMessage request,
        Func<JsonNode, Task<bool>> onEvent,
        Func<JsonNode, Task> onJson,
        CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode
            || response.Content.Headers.ContentType?.MediaType is not { } type
            || !type.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            ThrowIfFailed(response, body);
            await onJson(ParseJson(body));
            return;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        var data = new System.Text.StringBuilder();
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Length > 0 && !await Dispatch(data.ToString()))
                {
                    return;
                }

                data.Clear();
            }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (data.Length > 0)
                {
                    data.Append('\n');
                }

                data.Append(line.AsSpan(line.StartsWith("data: ", StringComparison.Ordinal) ? 6 : 5));
            }
        }

        if (data.Length > 0)
        {
            await Dispatch(data.ToString());
        }

        async Task<bool> Dispatch(string payload)
        {
            if (payload.Trim() == "[DONE]")
            {
                return false;
            }

            JsonNode? node;
            try
            {
                node = JsonNode.Parse(payload);
            }
            catch (JsonException)
            {
                throw new AiProviderException("The stream held an event that was not JSON.", transient: false);
            }

            return node is null || await onEvent(node);
        }
    }

    /// <summary>The message of an error a provider sent inside a stream.</summary>
    protected static string StreamError(JsonNode error) =>
        (error is JsonObject ? error["message"]?.GetValue<string>() : error.GetValue<string>()) ?? "The stream reported an error.";

    /// <summary>The message of an error body in the shapes providers use, or the start of the body.</summary>
    private static string ErrorText(string body)
    {
        try
        {
            var node = JsonNode.Parse(body);
            var error = node?["error"];
            var message = error is JsonObject ? error["message"]?.GetValue<string>() : error?.GetValue<string>();
            message ??= node?["message"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(message))
            {
                return message;
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
        }

        var text = body.Trim();
        return text.Length == 0 ? "no details" : text[..Math.Min(text.Length, 200)];
    }

    private static TimeSpan? RetryAfter(HttpResponseHeaders headers)
    {
        if (headers.RetryAfter?.Delta is { } delta)
        {
            return delta;
        }

        return headers.RetryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : null;
    }

    protected static int? Int(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    /// <summary>A tool call's arguments from the JSON text a model wrote; an empty object when it wrote none or no object.</summary>
    protected static JsonObject Arguments(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Collects the pieces of tool calls a stream hands out, by their position in the answer.</summary>
    protected sealed class ToolCallBuilder
    {
        private readonly SortedDictionary<int, (string? Id, string? Name, System.Text.StringBuilder Arguments)> calls = [];

        public bool Any => calls.Count > 0;

        public void Add(int index, string? id, string? name, string? arguments)
        {
            if (!calls.TryGetValue(index, out var call))
            {
                call = (null, null, new System.Text.StringBuilder());
            }

            call = (id is { Length: > 0 } ? id : call.Id, name is { Length: > 0 } ? name : call.Name, call.Arguments);
            call.Arguments.Append(arguments);
            calls[index] = call;
        }

        public IReadOnlyList<AiToolCall>? Build() =>
            calls.Count == 0
                ? null
                : [.. calls
                    .Where(call => call.Value.Name is not null)
                    .Select(call => new AiToolCall(
                        call.Value.Id ?? $"call_{call.Key}", call.Value.Name!, Arguments(call.Value.Arguments.ToString())))];
    }

    private sealed class OpenAiCompatible : AiProtocol
    {
        public static readonly OpenAiCompatible Instance = new();

        private const string MaxTokens = "max_tokens";
        private const string MaxCompletionTokens = "max_completion_tokens";

        /// <summary>Models (by address and name) that refused <c>max_tokens</c>, so later requests skip the refusal.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string BaseUrl, string Model), bool> NeedCompletionTokens = new();

        public override Task<AiCompletion> CompleteAsync(
            HttpClient http, AiEndpoint endpoint, string model, AiPrompt prompt, CancellationToken cancellationToken) =>
            WithTokenLimitAsync(endpoint, model, async limit =>
            {
                using var request = Request(HttpMethod.Post, endpoint, "/chat/completions");
                request.Content = JsonContent.Create(Body(model, prompt, stream: false, limit, IsOpenAi(endpoint)));
                return Read(await SendAsync(http, request, cancellationToken));
            });

        /// <summary>
        /// Sends with the name of the answer length limit the server takes. OpenAI's own API takes
        /// <c>max_completion_tokens</c> for every model, and its reasoning models refuse <c>max_tokens</c>; many other
        /// servers know only <c>max_tokens</c>. Elsewhere a refusal that asks for <c>max_completion_tokens</c> is
        /// answered by asking once more with it.
        /// </summary>
        private static async Task<T> WithTokenLimitAsync<T>(AiEndpoint endpoint, string model, Func<string, Task<T>> send)
        {
            var key = (endpoint.BaseUrl.TrimEnd('/'), model);
            var limit = IsOpenAi(endpoint) || NeedCompletionTokens.ContainsKey(key) ? MaxCompletionTokens : MaxTokens;
            try
            {
                return await send(limit);
            }
            catch (AiProviderException exception) when (limit == MaxTokens && AsksForCompletionTokens(exception))
            {
                var answer = await send(MaxCompletionTokens);
                NeedCompletionTokens[key] = true;
                return answer;
            }
        }

        private static bool IsOpenAi(AiEndpoint endpoint) =>
            Uri.TryCreate(endpoint.BaseUrl, UriKind.Absolute, out var uri)
            && uri.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase);

        private static bool AsksForCompletionTokens(AiProviderException exception) =>
            exception.Status == 400 && exception.Message.Contains(MaxCompletionTokens, StringComparison.Ordinal);

        public override Task<AiCompletion> StreamAsync(
            HttpClient http,
            AiEndpoint endpoint,
            string model,
            AiPrompt prompt,
            Func<string, Task> onText,
            CancellationToken cancellationToken) =>
            // A refusal comes before the stream starts, so nothing has been handed on yet when asking again.
            WithTokenLimitAsync(endpoint, model, limit => StreamOnceAsync(http, endpoint, model, prompt, limit, onText, cancellationToken));

        private static async Task<AiCompletion> StreamOnceAsync(
            HttpClient http,
            AiEndpoint endpoint,
            string model,
            AiPrompt prompt,
            string limit,
            Func<string, Task> onText,
            CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Post, endpoint, "/chat/completions");
            request.Content = JsonContent.Create(Body(model, prompt, stream: true, limit, IsOpenAi(endpoint)));

            var text = new System.Text.StringBuilder();
            var tools = new ToolCallBuilder();
            int? input = null, output = null;
            AiCompletion? whole = null;
            await StreamEventsAsync(
                http,
                request,
                async chunk =>
                {
                    if (chunk["error"] is { } error)
                    {
                        throw new AiProviderException(StreamError(error), transient: false);
                    }

                    if (chunk["usage"] is JsonObject usage)
                    {
                        input = Int(usage["prompt_tokens"]) ?? input;
                        output = Int(usage["completion_tokens"]) ?? output;
                    }

                    // The last chunk, with the token counts, has an empty list of choices.
                    if (chunk["choices"] is JsonArray { Count: > 0 } choices
                        && choices[0]?["delta"]?["content"] is JsonValue content
                        && content.TryGetValue<string>(out var piece)
                        && piece.Length > 0)
                    {
                        text.Append(piece);
                        await onText(piece);
                    }

                    if (chunk["choices"] is JsonArray { Count: > 0 } withCalls
                        && withCalls[0]?["delta"]?["tool_calls"] is JsonArray calls)
                    {
                        foreach (var call in calls.OfType<JsonObject>())
                        {
                            tools.Add(
                                Int(call["index"]) ?? 0,
                                Text(call["id"]),
                                Text(call["function"]?["name"]),
                                Text(call["function"]?["arguments"]));
                        }
                    }

                    return true;
                },
                async json =>
                {
                    whole = Read(json);
                    if (whole.Text.Length > 0)
                    {
                        await onText(whole.Text);
                    }
                },
                cancellationToken);

            return whole ?? new AiCompletion(text.ToString(), input, output, tools.Build());
        }

        private static string? Text(JsonNode? node) =>
            node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

        private static JsonObject Body(string model, AiPrompt prompt, bool stream, string limit, bool requireTool = false)
        {
            var messages = new JsonArray();
            if (!string.IsNullOrWhiteSpace(prompt.System))
            {
                messages.Add(new JsonObject { ["role"] = "system", ["content"] = prompt.System });
            }

            foreach (var message in prompt.Messages)
            {
                if (message.ToolResults is { Count: > 0 } results)
                {
                    foreach (var result in results)
                    {
                        messages.Add(new JsonObject { ["role"] = "tool", ["tool_call_id"] = result.CallId, ["content"] = result.Content });
                    }

                    continue;
                }

                var item = new JsonObject { ["role"] = message.Role, ["content"] = Content(message) };
                if (message.ToolCalls is { Count: > 0 } calls)
                {
                    if (string.IsNullOrEmpty(message.Content))
                    {
                        item["content"] = null;
                    }

                    item["tool_calls"] = new JsonArray([.. calls.Select(call => (JsonNode)new JsonObject
                    {
                        ["id"] = call.Id,
                        ["type"] = "function",
                        ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.Arguments.ToJsonString() },
                    })]);
                }

                messages.Add(item);
            }

            var body = new JsonObject
            {
                ["model"] = model,
                ["messages"] = messages,
                [limit] = prompt.MaxTokens,
                ["stream"] = stream,
            };
            if (prompt.Tools is { Count: > 0 } tools)
            {
                body["tools"] = new JsonArray([.. tools.Select(tool => (JsonNode)new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = tool.Name,
                        ["description"] = tool.Description,
                        ["parameters"] = tool.Parameters.DeepClone(),
                    },
                })]);
            }

            if (prompt.RequireTool && prompt.Tools is { Count: > 0 } && requireTool)
            {
                body["tool_choice"] = "required";
            }
            if (stream)
            {
                // Asks for the token counts in the last chunk; servers that do not know it ignore it.
                body["stream_options"] = new JsonObject { ["include_usage"] = true };
            }

            return body;
        }

        /// <summary>The text alone, or with images a list of parts with each image as a data URL.</summary>
        private static JsonNode Content(AiMessage message)
        {
            if (message.Images is not { Count: > 0 } images)
            {
                return JsonValue.Create(message.Content);
            }

            var parts = new JsonArray();
            foreach (var image in images)
            {
                parts.Add(new JsonObject
                {
                    ["type"] = "image_url",
                    ["image_url"] = new JsonObject { ["url"] = $"data:{image.MediaType};base64,{Convert.ToBase64String(image.Data)}" },
                });
            }

            parts.Add(new JsonObject { ["type"] = "text", ["text"] = message.Content });
            return parts;
        }

        private static AiCompletion Read(JsonNode answer)
        {
            var message = answer["choices"]?[0]?["message"]
                ?? throw new AiProviderException("The answer had no message.", transient: false);
            var calls = message["tool_calls"] is JsonArray list && list.Count > 0
                ? list.OfType<JsonObject>()
                    .Select((call, index) => new AiToolCall(
                        Text(call["id"]) ?? $"call_{index}",
                        Text(call["function"]?["name"]) ?? string.Empty,
                        Arguments(Text(call["function"]?["arguments"]))))
                    .Where(call => call.Name.Length > 0)
                    .ToList()
                : null;
            var text = Text(message["content"]);
            if (text is null && calls is null)
            {
                throw new AiProviderException("The answer had no message.", transient: false);
            }

            var usage = answer["usage"];
            return new AiCompletion(text ?? string.Empty, Int(usage?["prompt_tokens"]), Int(usage?["completion_tokens"]), calls);
        }

        public override async Task<IReadOnlyList<string>> ListModelsAsync(
            HttpClient http, AiEndpoint endpoint, CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Get, endpoint, "/models");
            var answer = await SendAsync(http, request, cancellationToken);
            return Ids(answer["data"]);
        }

        private static HttpRequestMessage Request(HttpMethod method, AiEndpoint endpoint, string path)
        {
            var request = new HttpRequestMessage(method, Url(endpoint, path));
            if (!string.IsNullOrEmpty(endpoint.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", endpoint.ApiKey);
            }

            return request;
        }
    }

    private sealed class Anthropic : AiProtocol
    {
        public static readonly Anthropic Instance = new();

        private const string Version = "2023-06-01";

        public override async Task<AiCompletion> CompleteAsync(
            HttpClient http, AiEndpoint endpoint, string model, AiPrompt prompt, CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Post, endpoint, "/v1/messages");
            request.Content = JsonContent.Create(Body(model, prompt, stream: false));
            return Read(await SendAsync(http, request, cancellationToken));
        }

        public override async Task<AiCompletion> StreamAsync(
            HttpClient http,
            AiEndpoint endpoint,
            string model,
            AiPrompt prompt,
            Func<string, Task> onText,
            CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Post, endpoint, "/v1/messages");
            request.Content = JsonContent.Create(Body(model, prompt, stream: true));

            var text = new System.Text.StringBuilder();
            var tools = new ToolCallBuilder();
            int? input = null, output = null;
            AiCompletion? whole = null;
            await StreamEventsAsync(
                http,
                request,
                async message =>
                {
                    var blockType = message["content_block"]?["type"]?.GetValue<string>();
                    var deltaType = message["delta"]?["type"]?.GetValue<string>();
                    switch (message["type"]?.GetValue<string>())
                    {
                        case "content_block_start" when blockType == "tool_use":
                            tools.Add(
                                Int(message["index"]) ?? 0,
                                message["content_block"]?["id"]?.GetValue<string>(),
                                message["content_block"]?["name"]?.GetValue<string>(),
                                null);
                            break;
                        case "content_block_delta" when deltaType == "input_json_delta":
                            tools.Add(Int(message["index"]) ?? 0, null, null, message["delta"]?["partial_json"]?.GetValue<string>());
                            break;
                        case "message_start":
                            input = Int(message["message"]?["usage"]?["input_tokens"]) ?? input;
                            output = Int(message["message"]?["usage"]?["output_tokens"]) ?? output;
                            break;
                        case "content_block_delta":
                            var piece = message["delta"]?["type"]?.GetValue<string>() == "text_delta"
                                ? message["delta"]?["text"]?.GetValue<string>()
                                : null;
                            if (!string.IsNullOrEmpty(piece))
                            {
                                text.Append(piece);
                                await onText(piece);
                            }

                            break;
                        case "message_delta":
                            output = Int(message["usage"]?["output_tokens"]) ?? output;
                            break;
                        case "message_stop":
                            return false;
                        case "error":
                            var error = message["error"];
                            var overloaded = error?["type"]?.GetValue<string>() is "overloaded_error" or "api_error";
                            throw new AiProviderException(
                                error is null ? "The stream reported an error." : StreamError(error), overloaded);
                    }

                    return true;
                },
                async json =>
                {
                    whole = Read(json);
                    if (whole.Text.Length > 0)
                    {
                        await onText(whole.Text);
                    }
                },
                cancellationToken);

            return whole ?? new AiCompletion(text.ToString(), input, output, tools.Build());
        }

        private static JsonObject Body(string model, AiPrompt prompt, bool stream)
        {
            var messages = new JsonArray();
            foreach (var message in prompt.Messages)
            {
                messages.Add(new JsonObject { ["role"] = message.Role, ["content"] = Content(message) });
            }


            var body = new JsonObject
            {
                ["model"] = model,
                ["max_tokens"] = prompt.MaxTokens,
                ["messages"] = messages,
            };
            if (!string.IsNullOrWhiteSpace(prompt.System))
            {
                body["system"] = prompt.System;
            }

            if (stream)
            {
                body["stream"] = true;
            }

            if (prompt.Tools is { Count: > 0 } offered)
            {
                body["tools"] = new JsonArray([.. offered.Select(tool => (JsonNode)new JsonObject
                {
                    ["name"] = tool.Name,
                    ["description"] = tool.Description,
                    ["input_schema"] = tool.Parameters.DeepClone(),
                })]);
            }

            if (prompt.RequireTool && prompt.Tools is { Count: > 0 })
            {
                body["tool_choice"] = new JsonObject { ["type"] = "any" };
            }

            return body;
        }

        /// <summary>
        /// The text alone; with images a list of blocks with each image as base64 data; with tool calls or results a
        /// list of <c>tool_use</c> or <c>tool_result</c> blocks.
        /// </summary>
        private static JsonNode Content(AiMessage message)
        {
            if (message.ToolResults is { Count: > 0 } results)
            {
                return new JsonArray([.. results.Select(result => (JsonNode)new JsonObject
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = result.CallId,
                    ["content"] = result.Content,
                })]);
            }

            if (message.ToolCalls is { Count: > 0 } calls)
            {
                var parts = new JsonArray();
                if (!string.IsNullOrWhiteSpace(message.Content))
                {
                    parts.Add(new JsonObject { ["type"] = "text", ["text"] = message.Content });
                }

                foreach (var call in calls)
                {
                    parts.Add(new JsonObject
                    {
                        ["type"] = "tool_use",
                        ["id"] = call.Id,
                        ["name"] = call.Name,
                        ["input"] = call.Arguments.DeepClone(),
                    });
                }

                return parts;
            }

            if (message.Images is not { Count: > 0 } images)
            {
                return JsonValue.Create(message.Content);
            }

            var blocks = new JsonArray();
            foreach (var image in images)
            {
                blocks.Add(new JsonObject
                {
                    ["type"] = "image",
                    ["source"] = new JsonObject
                    {
                        ["type"] = "base64",
                        ["media_type"] = image.MediaType,
                        ["data"] = Convert.ToBase64String(image.Data),
                    },
                });
            }

            blocks.Add(new JsonObject { ["type"] = "text", ["text"] = message.Content });
            return blocks;
        }

        private static AiCompletion Read(JsonNode answer)
        {
            if (answer["content"] is not JsonArray blocks)
            {
                throw new AiProviderException("The answer had no content.", transient: false);
            }

            var text = string.Concat(blocks
                .Where(block => block?["type"]?.GetValue<string>() == "text")
                .Select(block => block!["text"]?.GetValue<string>()));
            var calls = blocks
                .OfType<JsonObject>()
                .Where(block => block["type"]?.GetValue<string>() == "tool_use")
                .Select(block => new AiToolCall(
                    block["id"]?.GetValue<string>() ?? string.Empty,
                    block["name"]?.GetValue<string>() ?? string.Empty,
                    block["input"] as JsonObject is { } input ? (JsonObject)input.DeepClone() : []))
                .Where(call => call.Name.Length > 0)
                .ToList();
            var usage = answer["usage"];
            return new AiCompletion(text, Int(usage?["input_tokens"]), Int(usage?["output_tokens"]), calls.Count > 0 ? calls : null);
        }

        public override async Task<IReadOnlyList<string>> ListModelsAsync(
            HttpClient http, AiEndpoint endpoint, CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Get, endpoint, "/v1/models?limit=1000");
            var answer = await SendAsync(http, request, cancellationToken);
            return Ids(answer["data"]);
        }

        private static HttpRequestMessage Request(HttpMethod method, AiEndpoint endpoint, string path)
        {
            var request = new HttpRequestMessage(method, Url(endpoint, path));
            if (!string.IsNullOrEmpty(endpoint.ApiKey))
            {
                request.Headers.Add("x-api-key", endpoint.ApiKey);
            }

            request.Headers.Add("anthropic-version", Version);
            return request;
        }
    }

    private static IReadOnlyList<string> Ids(JsonNode? data) =>
        data is JsonArray items
            ? [.. items
                .Select(item => item?["id"] is JsonValue id && id.TryGetValue<string>(out var value) ? value : null)
                .OfType<string>()
                .Order(StringComparer.Ordinal)]
            : throw new AiProviderException("The answer had no model list.", transient: false);
}
