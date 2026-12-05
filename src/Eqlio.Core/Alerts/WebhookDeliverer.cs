using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Alerts;

/// <summary>Hands deliveries to whatever makes their attempts.</summary>
public interface IWebhookQueue
{
    void Enqueue(Guid deliveryId);

    void Schedule(Guid deliveryId, TimeSpan delay);
}

/// <summary>Makes the attempts of a webhook delivery and records each outcome; a failed attempt schedules the next.</summary>
public sealed class WebhookDeliverer(
    EqlioDbContext db,
    WebhookClient client,
    SecretProtector secrets,
    IWebhookQueue queue,
    TimeProvider time,
    ILogger<WebhookDeliverer> logger)
{
    /// <summary>Makes the next attempt of a pending delivery; does nothing for one that is finished or gone.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task DeliverAsync(Guid deliveryId, CancellationToken cancellationToken)
    {
        var delivery = await db.Set<WebhookDelivery>().FirstOrDefaultAsync(d => d.Id == deliveryId, cancellationToken);
        if (delivery is not { Status: WebhookDeliveryStatus.Pending })
        {
            return;
        }

        var webhook = await db.Set<Webhook>().AsNoTracking().FirstOrDefaultAsync(w => w.Id == delivery.WebhookId, cancellationToken);
        if (webhook is null)
        {
            return;
        }

        var result = await AttemptAsync(webhook, delivery, cancellationToken);
        if (!result.Succeeded && result.Retry && delivery.Attempts < WebhookDelivery.MaxAttempts)
        {
            var delay = WebhookDelivery.RetryDelays[Math.Min(delivery.Attempts, WebhookDelivery.RetryDelays.Count) - 1];
            delivery.NextAttemptAt = time.GetUtcNow() + delay;
            await db.SaveChangesAsync(cancellationToken);
            queue.Schedule(delivery.Id, delay);
            logger.LogInformation(
                "Webhook delivery {DeliveryId} ({Event}) failed at attempt {Attempt}; next in {Delay}",
                delivery.Id, delivery.Event, delivery.Attempts, delay);
            return;
        }

        if (!result.Succeeded)
        {
            delivery.Status = WebhookDeliveryStatus.Failed;
            logger.LogWarning(
                "Webhook delivery {DeliveryId} ({Event}) failed after {Attempts} attempts: {Error}",
                delivery.Id, delivery.Event, delivery.Attempts, delivery.Error);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Makes one attempt and records it on <paramref name="delivery"/> (not saved).</summary>
    public async Task<WebhookResult> AttemptAsync(Webhook webhook, WebhookDelivery delivery, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        WebhookResult result;
        if (!webhook.Enabled)
        {
            result = new WebhookResult(false, null, "The webhook is turned off.", false);
        }
        else if (webhook.IsChat)
        {
            if (webhook.UrlCipher is null || secrets.TryUnprotect(webhook.UrlCipher, SecretProtector.ChatWebhookUrl) is not { } url)
            {
                result = new WebhookResult(false, null, "The address cannot be read (the key ring was lost); enter it again.", false);
            }
            else if (ChatChannels.CheckAddress(webhook.Kind, url, client.Policy) is { } refused)
            {
                result = new WebhookResult(false, null, "Address refused: " + refused, false);
            }
            else
            {
                result = await client.PostAsync(url, delivery.Event, delivery.Id, delivery.Payload, null, now, cancellationToken);
            }
        }
        else if (secrets.TryUnprotect(webhook.SecretCipher, SecretProtector.WebhookSecret) is not { } secret)
        {
            result = new WebhookResult(false, null, "The secret cannot be read (the key ring was lost); enter a new one.", false);
        }
        else
        {
            result = await client.PostAsync(webhook.Url, delivery.Event, delivery.Id, delivery.Payload, secret, now, cancellationToken);
        }

        delivery.Attempts++;
        delivery.LastAttemptAt = now;
        delivery.NextAttemptAt = null;
        delivery.ResponseStatus = result.Status;
        delivery.Error = result.Error is { Length: > WebhookDelivery.ErrorMaxLength } tooLong ? tooLong[..WebhookDelivery.ErrorMaxLength] : result.Error;
        if (result.Succeeded)
        {
            delivery.Status = WebhookDeliveryStatus.Succeeded;
        }

        return result;
    }
}

/// <summary>Runs deliveries on the alerts queue, which the API's job server works on.</summary>
public sealed class HangfireWebhookQueue(IBackgroundJobClient jobs) : IWebhookQueue
{
    public void Enqueue(Guid deliveryId) =>
        jobs.Enqueue<WebhookDeliverer>(ScanAlerts.Queue, deliverer => deliverer.DeliverAsync(deliveryId, CancellationToken.None));

    public void Schedule(Guid deliveryId, TimeSpan delay) =>
        jobs.Schedule<WebhookDeliverer>(ScanAlerts.Queue, deliverer => deliverer.DeliverAsync(deliveryId, CancellationToken.None), delay);
}
