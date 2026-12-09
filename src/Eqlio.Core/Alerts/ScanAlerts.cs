using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Alerts;

/// <summary>Tells whatever sends alerts that a scan has finished.</summary>
public interface IScanAlertQueue
{
    void ScanFinished(Guid scanId);
}

/// <summary>
/// The installation's public address (<c>PublicUrl</c>) that links in alerts and webhook events start with; without
/// one, they carry no links.
/// </summary>
public sealed record AlertLinks(string? PublicUrl);

/// <summary>
/// Sends the alerts of a finished scan once: the project's e-mail when one of its rules is met, and a delivery to each of
/// its webhooks and chat channels for every event they are subscribed to. Runs on the API's job server, which holds the key ring the mail
/// password and webhook secrets are encrypted with.
/// </summary>
public sealed class ScanAlerts(
    EqlioDbContext db,
    SecretProtector secrets,
    IMailSender mail,
    IWebhookQueue webhooks,
    AlertLinks links,
    TimeProvider time,
    ILogger<ScanAlerts> logger)
{
    public const string Queue = "alerts";

    /// <summary>Attempts at sending an alert e-mail before giving up.</summary>
    public const int MailAttempts = 3;

    public static TimeSpan MailRetryDelay { get; set; } = TimeSpan.FromSeconds(20);

    [AutomaticRetry(Attempts = 0)]
    public async Task SendAsync(Guid scanId, CancellationToken cancellationToken)
    {
        // Claimed once, so a scan whose end is reported twice sends its alerts once.
        var now = time.GetUtcNow();
        var claimed = await db.Scans
            .Where(scan => scan.Id == scanId && scan.AlertedAt == null &&
                           (scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Failed || scan.Status == ScanStatus.Interrupted))
            .ExecuteUpdateAsync(set => set.SetProperty(scan => scan.AlertedAt, now), cancellationToken);
        if (claimed == 0)
        {
            return;
        }

        var facts = await ScanFacts.LoadAsync(db, scanId, cancellationToken);
        if (facts is null)
        {
            return;
        }

        await QueueWebhooksAsync(facts, now, cancellationToken);
        await MailAsync(facts, cancellationToken);
    }

    private async Task QueueWebhooksAsync(ScanFacts facts, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hooks = await db.Set<Webhook>()
            .AsNoTracking()
            .Where(hook => hook.ProjectId == facts.Project.Id && hook.Enabled)
            .ToListAsync(cancellationToken);
        if (hooks.Count == 0)
        {
            return;
        }

        var events = WebhookEvents.ForScan(facts, links.PublicUrl, now);
        var deliveries = new List<WebhookDelivery>();
        foreach (var hook in hooks)
        {
            foreach (var webhookEvent in events.Where(e => hook.Events.HasFlag(WebhookEvents.Names[e.Type])))
            {
                var id = Guid.CreateVersion7();
                deliveries.Add(new WebhookDelivery
                {
                    Id = id,
                    WebhookId = hook.Id,
                    Event = webhookEvent.Type,
                    ScanId = facts.Scan.Id,
                    Payload = hook.IsChat ? ChatMessages.ForScan(hook.Kind, webhookEvent.Type, facts, links.PublicUrl) : webhookEvent.Serialize(id),
                    CreatedAt = now,
                    NextAttemptAt = now,
                });
            }
        }

        db.Set<WebhookDelivery>().AddRange(deliveries);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var delivery in deliveries)
        {
            webhooks.Enqueue(delivery.Id);
        }
    }

    private async Task MailAsync(ScanFacts facts, CancellationToken cancellationToken)
    {
        var rules = facts.Project.Alerts;
        if (rules is not { Recipients.Count: > 0 })
        {
            return;
        }

        var reasons = AlertReasons.For(facts, rules);
        if (!reasons.Any)
        {
            return;
        }

        var settings = await db.Set<MailSettings>().AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            logger.LogInformation("Scan {ScanId} meets an alert rule, but no mail server is set up", facts.Scan.Id);
            return;
        }

        string? password = null;
        if (settings.PasswordCipher is { } cipher && (password = secrets.TryUnprotect(cipher, SecretProtector.MailPassword)) is null)
        {
            logger.LogWarning("The mail server password cannot be read (the key ring was lost); the alert of scan {ScanId} is not sent", facts.Scan.Id);
            return;
        }

        var message = AlertMail.ForScan(facts, reasons, rules.Recipients, links.PublicUrl);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await mail.SendAsync(settings, password, message, cancellationToken);
                logger.LogInformation("Sent the alert of scan {ScanId} to {Count} recipients", facts.Scan.Id, message.To.Count);
                return;
            }
            catch (MailException exception) when (attempt < MailAttempts)
            {
                logger.LogWarning("Sending the alert of scan {ScanId} failed (attempt {Attempt}): {Error}", facts.Scan.Id, attempt, exception.Message);
                await Task.Delay(MailRetryDelay, cancellationToken);
            }
            catch (MailException exception)
            {
                logger.LogError("Sending the alert of scan {ScanId} failed; giving up: {Error}", facts.Scan.Id, exception.Message);
                return;
            }
        }
    }
}

/// <summary>Queues a finished scan's alerts and issue tracker work on the alerts queue, which the API's job server works on.</summary>
public sealed class HangfireScanAlertQueue(IBackgroundJobClient jobs) : IScanAlertQueue
{
    public void ScanFinished(Guid scanId)
    {
        jobs.Enqueue<ScanAlerts>(ScanAlerts.Queue, alerts => alerts.SendAsync(scanId, CancellationToken.None));
        jobs.Enqueue<Trackers.IssueTrackerSync>(ScanAlerts.Queue, sync => sync.ScanFinishedAsync(scanId, CancellationToken.None));
    }
}
