using Eqlio.Core.Ai;

namespace Eqlio.Api.Ai;

/// <summary>
/// The body of create and update. <see cref="ApiKey"/> left out (or null) keeps the stored key, an empty string removes
/// it, any other value replaces it. A missing limit takes its default.
/// </summary>
public record AiProviderRequest(
    string? Name,
    string? Kind,
    string? BaseUrl,
    string? ApiKey,
    int? TimeoutSeconds,
    int? MaxRetries,
    int? MaxConcurrency)
{
    public const string KeyAgainMessage =
        "Enter the key again or remove it: a stored key is only sent to the address and type it was entered for.";

    public static readonly IReadOnlyDictionary<string, AiProviderKind> Kinds = new Dictionary<string, AiProviderKind>
    {
        ["openAiCompatible"] = AiProviderKind.OpenAiCompatible,
        ["anthropic"] = AiProviderKind.Anthropic,
    };

    public bool TryValidate(bool isNew, out ValidAiProvider provider, out Dictionary<string, string[]> errors)
    {
        errors = [];
        provider = null!;

        var name = Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["name"] = ["Enter a name."];
        }
        else if (name.Length > AiProvider.NameMaxLength)
        {
            errors["name"] = [$"Use at most {AiProvider.NameMaxLength} characters."];
        }

        AiProviderKind kind = default;
        if (Kind is null || !Kinds.TryGetValue(Kind.Trim(), out kind))
        {
            errors["kind"] = [$"Choose one of: {string.Join(", ", Kinds.Keys)}."];
        }

        var baseUrl = BaseUrl?.Trim() ?? string.Empty;
        if (baseUrl.Length == 0 && kind == AiProviderKind.Anthropic && !errors.ContainsKey("kind"))
        {
            baseUrl = AiProvider.AnthropicDefaultBaseUrl;
        }

        if (!TryCleanUrl(baseUrl, out var cleanUrl))
        {
            errors["baseUrl"] = ["Enter a full http or https address without a user name, query or fragment."];
        }

        var apiKey = ApiKey?.Trim();
        if (apiKey is { Length: > AiProvider.ApiKeyMaxLength })
        {
            errors["apiKey"] = [$"Use at most {AiProvider.ApiKeyMaxLength} characters."];
        }
        else if (apiKey is not null && apiKey.Any(char.IsControl))
        {
            errors["apiKey"] = ["The key cannot contain line breaks or control characters."];
        }

        var timeout = TimeoutSeconds ?? AiProvider.DefaultTimeoutSeconds;
        if (timeout is < AiProvider.MinTimeoutSeconds or > AiProvider.MaxTimeoutSeconds)
        {
            errors["timeoutSeconds"] = [$"Use {AiProvider.MinTimeoutSeconds} to {AiProvider.MaxTimeoutSeconds}."];
        }

        var retries = MaxRetries ?? AiProvider.DefaultMaxRetries;
        if (retries is < 0 or > AiProvider.MaxMaxRetries)
        {
            errors["maxRetries"] = [$"Use 0 to {AiProvider.MaxMaxRetries}."];
        }

        var concurrency = MaxConcurrency ?? AiProvider.DefaultMaxConcurrency;
        if (concurrency is < 1 or > AiProvider.MaxMaxConcurrency)
        {
            errors["maxConcurrency"] = [$"Use 1 to {AiProvider.MaxMaxConcurrency}."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        // On create there is nothing to keep, so a missing key means none.
        var keyChange = apiKey is null
            ? isNew ? ApiKeyChange.Remove : ApiKeyChange.Keep
            : apiKey.Length == 0 ? ApiKeyChange.Remove : ApiKeyChange.Replace;
        provider = new ValidAiProvider(name, kind, cleanUrl!, keyChange, apiKey, timeout, retries, concurrency);
        return true;
    }

    private static bool TryCleanUrl(string input, out string? url)
    {
        url = null;
        if (input.Length is 0 or > AiProvider.BaseUrlMaxLength
            || !Uri.TryCreate(input, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment))
        {
            return false;
        }

        url = uri.AbsoluteUri.TrimEnd('/');
        return true;
    }
}

public enum ApiKeyChange
{
    Keep,
    Remove,
    Replace,
}

public record ValidAiProvider(
    string Name,
    AiProviderKind Kind,
    string BaseUrl,
    ApiKeyChange KeyChange,
    string? ApiKey,
    int TimeoutSeconds,
    int MaxRetries,
    int MaxConcurrency)
{
    public void ApplyTo(AiProvider provider, SecretProtector secrets, DateTimeOffset now)
    {
        provider.Name = Name;
        provider.Kind = Kind;
        provider.BaseUrl = BaseUrl;
        provider.TimeoutSeconds = TimeoutSeconds;
        provider.MaxRetries = MaxRetries;
        provider.MaxConcurrency = MaxConcurrency;
        provider.ApiKeyCipher = KeyChange switch
        {
            ApiKeyChange.Remove => null,
            ApiKeyChange.Replace => secrets.Protect(ApiKey!),
            _ => provider.ApiKeyCipher,
        };
        provider.UpdatedAt = now;
    }
}
