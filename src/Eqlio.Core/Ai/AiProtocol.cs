using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Ai;

/// <summary>A message of a conversation; <see cref="Role"/> is <c>user</c> or <c>assistant</c>.</summary>
public record AiMessage(string Role, string Content)
{
    public static AiMessage User(string content) => new("user", content);
}

/// <summary>What to ask: the instructions, the conversation and the longest answer wanted.</summary>
public record AiPrompt(string? System, IReadOnlyList<AiMessage> Messages, int MaxTokens = 1024);

/// <summary>A model's answer and the tokens the provider counted, when it says.</summary>
public record AiCompletion(string Text, int? InputTokens, int? OutputTokens);

/// <summary>Where to send a request and the key to send with it.</summary>
public record AiEndpoint(string BaseUrl, string? ApiKey);

/// <summary>A provider answered with an error, or with something that is not an answer.</summary>
public sealed class AiProviderException(string message, bool transient, TimeSpan? retryAfter = null)
    : Exception(message)
{
    /// <summary>The same request may succeed later (rate limit, overload, server error).</summary>
    public bool Transient { get; } = transient;

    public TimeSpan? RetryAfter { get; } = retryAfter;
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

    protected static string Url(AiEndpoint endpoint, string path) => endpoint.BaseUrl.TrimEnd('/') + path;

    protected static async Task<JsonNode> SendAsync(HttpClient http, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            var transient = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
                || status >= 500;
            throw new AiProviderException($"HTTP {status}: {ErrorText(body)}", transient, RetryAfter(response.Headers));
        }

        try
        {
            return JsonNode.Parse(body) ?? throw new AiProviderException("The answer was empty.", transient: false);
        }
        catch (JsonException)
        {
            throw new AiProviderException("The answer was not JSON.", transient: false);
        }
    }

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

    private sealed class OpenAiCompatible : AiProtocol
    {
        public static readonly OpenAiCompatible Instance = new();

        public override async Task<AiCompletion> CompleteAsync(
            HttpClient http, AiEndpoint endpoint, string model, AiPrompt prompt, CancellationToken cancellationToken)
        {
            var messages = new JsonArray();
            if (!string.IsNullOrWhiteSpace(prompt.System))
            {
                messages.Add(new JsonObject { ["role"] = "system", ["content"] = prompt.System });
            }

            foreach (var message in prompt.Messages)
            {
                messages.Add(new JsonObject { ["role"] = message.Role, ["content"] = message.Content });
            }

            var body = new JsonObject
            {
                ["model"] = model,
                ["messages"] = messages,
                ["max_tokens"] = prompt.MaxTokens,
                ["stream"] = false,
            };

            using var request = Request(HttpMethod.Post, endpoint, "/chat/completions");
            request.Content = JsonContent.Create(body);
            var answer = await SendAsync(http, request, cancellationToken);
            var text = answer["choices"]?[0]?["message"]?["content"]?.GetValue<string>()
                ?? throw new AiProviderException("The answer had no message.", transient: false);
            var usage = answer["usage"];
            return new AiCompletion(text, Int(usage?["prompt_tokens"]), Int(usage?["completion_tokens"]));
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
            var messages = new JsonArray();
            foreach (var message in prompt.Messages)
            {
                messages.Add(new JsonObject { ["role"] = message.Role, ["content"] = message.Content });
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

            using var request = Request(HttpMethod.Post, endpoint, "/v1/messages");
            request.Content = JsonContent.Create(body);
            var answer = await SendAsync(http, request, cancellationToken);
            if (answer["content"] is not JsonArray blocks)
            {
                throw new AiProviderException("The answer had no content.", transient: false);
            }

            var text = string.Concat(blocks
                .Where(block => block?["type"]?.GetValue<string>() == "text")
                .Select(block => block!["text"]?.GetValue<string>()));
            var usage = answer["usage"];
            return new AiCompletion(text, Int(usage?["input_tokens"]), Int(usage?["output_tokens"]));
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
