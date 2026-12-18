namespace Eqlio.Core.Ai;

/// <summary>One request to a provider, with its outcome and the tokens it used. Holds no prompt and no answer.</summary>
public class AiUsage
{
    public const int ErrorMaxLength = 500;

    public long Id { get; set; }

    /// <summary>Null once the provider has been deleted; <see cref="ProviderName"/> keeps its name.</summary>
    public Guid? ProviderId { get; set; }

    public required string ProviderName { get; set; }

    /// <summary>The person the request was made for, when a task records it (the assistant); null once they are deleted.</summary>
    public Guid? UserId { get; set; }

    /// <summary>The task the request was for; null for a connection test.</summary>
    public AiTask? Task { get; set; }

    public string? Model { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public int DurationMs { get; set; }

    /// <summary>Attempts made, retries included.</summary>
    public int Attempts { get; set; }

    public bool Succeeded { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }

    /// <summary>Why the request failed, with the API key removed.</summary>
    public string? Error { get; set; }
}
