namespace Eqlio.Core.Ai;

/// <summary>The wire protocol a provider speaks.</summary>
public enum AiProviderKind
{
    /// <summary>The chat completions API that many services and local model servers offer.</summary>
    OpenAiCompatible,

    /// <summary>The Messages API.</summary>
    Anthropic,
}

/// <summary>
/// An AI service the operator has set up: where it is, its key, and the limits Eqlio keeps to when calling it.
/// Nothing is sent anywhere until at least one provider exists and a task is given a model on it.
/// </summary>
public class AiProvider
{
    public const int NameMaxLength = 100;
    public const int BaseUrlMaxLength = 2048;
    public const int ApiKeyMaxLength = 4096;

    public const int DefaultTimeoutSeconds = 60;
    public const int MinTimeoutSeconds = 5;
    public const int MaxTimeoutSeconds = 600;
    public const int DefaultMaxRetries = 2;
    public const int MaxMaxRetries = 5;
    public const int DefaultMaxConcurrency = 2;
    public const int MaxMaxConcurrency = 20;

    /// <summary>Used when an Anthropic provider leaves the address empty.</summary>
    public const string AnthropicDefaultBaseUrl = "https://api.anthropic.com";

    public Guid Id { get; set; }

    public required string Name { get; set; }

    public AiProviderKind Kind { get; set; }

    /// <summary>
    /// For <see cref="AiProviderKind.OpenAiCompatible"/> the address the API's paths start from, usually ending in
    /// <c>/v1</c>; for <see cref="AiProviderKind.Anthropic"/> the host, without <c>/v1</c>.
    /// </summary>
    public required string BaseUrl { get; set; }

    /// <summary>The API key, encrypted with <see cref="SecretProtector"/>; null when the provider needs none.</summary>
    public string? ApiKeyCipher { get; set; }

    /// <summary>How long one attempt may take.</summary>
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

    /// <summary>Further attempts after a failure that may pass on its own (time-out, rate limit, server error).</summary>
    public int MaxRetries { get; set; } = DefaultMaxRetries;

    /// <summary>Requests to this provider at the same time; more wait their turn.</summary>
    public int MaxConcurrency { get; set; } = DefaultMaxConcurrency;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
