using System.Text;
using Eqlio.Core.Network;

namespace Eqlio.Core.Alerts;

/// <summary>The outcome of posting an event: the receiver's status, or why there was none.</summary>
/// <param name="Retry">Whether a later attempt may succeed; false for a refused address and most 4xx answers.</param>
public sealed record WebhookResult(bool Succeeded, int? Status, string? Error, bool Retry);

/// <summary>
/// Posts webhook events. The address must pass the same internal-network check as scanned sites
/// (<see cref="ScanTargetPolicy"/>, <c>Scanner:AllowedPrivateTargets</c>), and the connection is made to exactly the
/// addresses that were checked, so a name cannot resolve to a public address for the check and an internal one for the
/// request. Redirects are not followed. Through the organisation's proxy (<c>HTTPS_PROXY</c> …) the host is checked
/// here and the proxy connects.
/// </summary>
public sealed class WebhookClient(ScanTargetPolicy policy)
{
    public const string EventHeader = "Eqlio-Event";
    public const string DeliveryHeader = "Eqlio-Delivery";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public ScanTargetPolicy Policy => policy;

    /// <summary>Checks an address as a delivery would, without sending anything.</summary>
    /// <returns>Null when it may be used, otherwise why not, in English.</returns>
    public async Task<string?> CheckAsync(string url, CancellationToken cancellationToken)
    {
        var decision = await policy.CheckUrlAsync(url, cancellationToken);
        return decision.Allowed ? null : Refusal(decision);
    }

    /// <summary>Why an address is refused, in English, worded for a webhook rather than a scan.</summary>
    private static string Refusal(TargetDecision decision) => decision.Problem?.Code switch
    {
        Scans.ScanProblemCode.PrivateAddress or Scans.ScanProblemCode.LocalHost =>
            $"{decision.Host} is on the internal network. Webhooks are sent there only when it is listed in {ScanTargetPolicy.ConfigurationKey}.",
        Scans.ScanProblemCode.HostNotFound => $"The host name {decision.Host} could not be found.",
        _ => decision.Reason ?? "The address cannot be used.",
    };

    /// <param name="secret">The signing secret; null for a chat channel, which is not signed and gets no Eqlio headers.</param>
    public async Task<WebhookResult> PostAsync(
        string url, string eventType, Guid deliveryId, string body, string? secret, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var decision = await policy.CheckUrlAsync(url, cancellationToken);
        if (!decision.Allowed)
        {
            return new WebhookResult(false, null, "Address refused: " + Refusal(decision), false);
        }

        var uri = new Uri(url);
        using var handler = GuardedHttp.CreateHandler(policy, decision, uri);
        using var client = new HttpClient(handler) { Timeout = Timeout };
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.UserAgent.ParseAdd("Eqlio-Webhook/1");
        if (secret is not null)
        {
            request.Headers.Add(EventHeader, eventType);
            request.Headers.Add(DeliveryHeader, deliveryId.ToString());
            request.Headers.Add(WebhookSignature.Header, WebhookSignature.HeaderValue(secret, now.ToUnixTimeSeconds(), body));
        }

        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                return new WebhookResult(true, status, null, false);
            }

            var retry = status is >= 500 or 408 or 429;
            var error = status is >= 300 and < 400
                ? $"The receiver answered {status} (a redirect, which is not followed)."
                : $"The receiver answered {status}.";
            return new WebhookResult(false, status, error, retry);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new WebhookResult(false, null, $"No answer within {Timeout.TotalSeconds:0} seconds.", true);
        }
        catch (HttpRequestException exception)
        {
            return new WebhookResult(false, null, "Could not connect: " + GuardedHttp.Describe(exception), true);
        }
    }
}
