namespace Eqlio.Core.Alerts;

/// <summary>What a webhook is called for. The names on the wire are in <see cref="WebhookEvents"/>.</summary>
[Flags]
public enum WebhookEventTypes
{
    None = 0,
    ScanCompleted = 1,
    ScanFailed = 2,
    IssuesNew = 4,
    IssuesFixed = 8,
    All = ScanCompleted | ScanFailed | IssuesNew | IssuesFixed,
}

/// <summary>What a webhook posts: Eqlio's signed JSON events, or a chat message in a chat service's own format.</summary>
public enum WebhookKind
{
    /// <summary>Eqlio's JSON events, signed with a secret the receiver knows (<c>docs/webhooks.md</c>).</summary>
    Webhook,

    /// <summary>A Slack incoming webhook.</summary>
    Slack,

    /// <summary>A Microsoft Teams workflow webhook ("When a Teams webhook request is received").</summary>
    Teams,

    /// <summary>A Discord channel webhook.</summary>
    Discord,
}

/// <summary>
/// An address of a project that Eqlio posts scan and issue events to: signed JSON events for a
/// <see cref="WebhookKind.Webhook"/> (see <c>docs/webhooks.md</c>), or messages to a chat channel
/// (see <c>docs/chat-notifications.md</c>).
/// </summary>
public class Webhook
{
    public const int UrlMaxLength = 2048;
    public const int SecretMinLength = 16;
    public const int SecretMaxLength = 256;
    public const int MaxPerProject = 10;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public WebhookKind Kind { get; set; } = WebhookKind.Webhook;

    /// <summary>
    /// The address events are posted to. For a chat channel, whose address is its secret, only the scheme and host
    /// (<c>https://hooks.slack.com/…</c>) to show; the address itself is in <see cref="UrlCipher"/>.
    /// </summary>
    public required string Url { get; set; }

    /// <summary>
    /// A chat channel's full address, encrypted with <see cref="Ai.SecretProtector"/> (<see cref="Ai.SecretProtector.ChatWebhookUrl"/>);
    /// never sent back by the API. Empty for a <see cref="WebhookKind.Webhook"/>.
    /// </summary>
    public string? UrlCipher { get; set; }

    /// <summary>
    /// The signing secret, encrypted with <see cref="Ai.SecretProtector"/>; never sent back by the API. Empty for a chat
    /// channel, which is not signed.
    /// </summary>
    public required string SecretCipher { get; set; }

    public bool IsChat => Kind != WebhookKind.Webhook;

    public WebhookEventTypes Events { get; set; } = WebhookEventTypes.All;

    public bool Enabled { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Where a delivery stands.</summary>
public enum WebhookDeliveryStatus
{
    /// <summary>Waiting for its first or next attempt.</summary>
    Pending,

    /// <summary>The receiver answered with a 2xx status.</summary>
    Succeeded,

    /// <summary>Every attempt failed, or the address was refused; it is not tried again.</summary>
    Failed,
}

/// <summary>One event sent, or to be sent, to a webhook, with how its attempts went.</summary>
public class WebhookDelivery
{
    public const int ErrorMaxLength = 500;

    /// <summary>Attempts in all: the first and the retries.</summary>
    public const int MaxAttempts = 6;

    /// <summary>How long after a failed attempt the next one is made, by the number of attempts made so far.</summary>
    public static readonly IReadOnlyList<TimeSpan> RetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2),
        TimeSpan.FromHours(6),
    ];

    /// <summary>Also sent as the <c>Eqlio-Delivery</c> header and the body's <c>id</c>; the same on every attempt.</summary>
    public Guid Id { get; set; }

    public Guid WebhookId { get; set; }

    /// <summary>The event's name on the wire, for example <c>scan.completed</c>.</summary>
    public required string Event { get; set; }

    /// <summary>The scan the event is about; empty for a test event or once the scan is deleted.</summary>
    public Guid? ScanId { get; set; }

    /// <summary>The JSON body, exactly as signed and sent.</summary>
    public required string Payload { get; set; }

    public WebhookDeliveryStatus Status { get; set; } = WebhookDeliveryStatus.Pending;

    public int Attempts { get; set; }

    /// <summary>The receiver's HTTP status at the last attempt; empty when there was no answer.</summary>
    public int? ResponseStatus { get; set; }

    /// <summary>Why the last attempt failed, in English; empty after a success.</summary>
    public string? Error { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastAttemptAt { get; set; }

    /// <summary>When the next attempt is due; empty when none is.</summary>
    public DateTimeOffset? NextAttemptAt { get; set; }
}
