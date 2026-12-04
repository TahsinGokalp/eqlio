using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Alerts;

/// <summary>A project's alert e-mails and its webhooks, with the record of their deliveries.</summary>
public static class AlertEndpoints
{
    public const int DeliveryListLimit = 50;

    public static void MapAlertEndpoints(this RouteGroupBuilder api)
    {
        var projects = api.MapGroup("/projects/{id:guid}").WithTags("Alerts").RequireRole(UserRole.Admin);
        projects.MapGet("/alerts", GetAlerts)
            .WithSummary("Who is told about the project's scans by e-mail and when, and whether a mail server is set")
            .Produces<ProjectAlertsDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPut("/alerts", UpdateAlerts)
            .WithSummary("Replace the project's alert e-mail rules: recipients, new issues from a severity, failed scans, a score drop")
            .Produces<ProjectAlertsDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        projects.MapGet("/webhooks", ListWebhooks)
            .WithSummary("The project's webhooks, each with its last delivery; secrets are never sent back")
            .Produces<IReadOnlyList<WebhookDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPost("/webhooks", CreateWebhook)
            .WithSummary("Add a webhook: an address that passes the internal-network check, a signing secret and its events")
            .Produces<WebhookDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPut("/webhooks/{webhookId:guid}", UpdateWebhook)
            .WithSummary("Replace a webhook's address, events and state; a secret left out keeps the stored one")
            .Produces<WebhookDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapDelete("/webhooks/{webhookId:guid}", DeleteWebhook)
            .WithSummary("Remove a webhook with its deliveries")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapPost("/webhooks/{webhookId:guid}/test", TestWebhook)
            .WithSummary("Send a ping event to the webhook now, once, and record it with its deliveries")
            .Produces<WebhookDeliveryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        projects.MapGet("/webhooks/{webhookId:guid}/deliveries", ListDeliveries)
            .WithSummary("The webhook's 50 most recent deliveries, newest first, with their attempts and outcome")
            .Produces<IReadOnlyList<WebhookDeliveryDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetAlerts(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(ProjectAlertsDto.From(project.Alerts, await db.MailSettings.AnyAsync(cancellationToken)));
    }

    private static async Task<IResult> UpdateAlerts(
        Guid id, ProjectAlertsRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var alerts, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        project.Alerts = alerts;
        project.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ProjectAlertsDto.From(alerts, await db.MailSettings.AnyAsync(cancellationToken)));
    }

    private static async Task<IResult> ListWebhooks(Guid id, EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var hooks = await db.Webhooks.AsNoTracking()
            .Where(hook => hook.ProjectId == id)
            .OrderBy(hook => hook.CreatedAt)
            .ToListAsync(cancellationToken);
        var ids = hooks.Select(hook => hook.Id).ToList();
        var last = await db.WebhookDeliveries.AsNoTracking()
            .Where(delivery => ids.Contains(delivery.WebhookId))
            .GroupBy(delivery => delivery.WebhookId)
            .Select(group => group.OrderByDescending(delivery => delivery.CreatedAt).First())
            .ToListAsync(cancellationToken);
        var lastById = last.ToDictionary(delivery => delivery.WebhookId);
        return Results.Ok(hooks.Select(hook => WebhookDto.From(hook, secrets, lastById.GetValueOrDefault(hook.Id))).ToList());
    }

    private static async Task<IResult> CreateWebhook(
        Guid id,
        WebhookRequest request,
        HttpContext context,
        EqlioDbContext db,
        SecretProtector secrets,
        WebhookClient client,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var (valid, errors) = await request.ValidateAsync(isNew: true, client, cancellationToken);
        if (valid is null)
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.Webhooks.CountAsync(hook => hook.ProjectId == id, cancellationToken) >= Webhook.MaxPerProject)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["url"] = [$"A project can have at most {Webhook.MaxPerProject} webhooks."],
            });
        }

        var now = time.GetUtcNow();
        var hook = new Webhook
        {
            Id = Guid.CreateVersion7(),
            ProjectId = id,
            Url = valid.Url,
            SecretCipher = secrets.Protect(valid.Secret!, SecretProtector.WebhookSecret),
            Events = valid.Events,
            Enabled = valid.Enabled,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Webhooks.Add(hook);
        db.Record(context, SecurityEventKind.WebhookCreated, WebhookHost(hook.Url), projectId: id);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/webhooks/{hook.Id}", WebhookDto.From(hook, secrets, null));
    }

    private static async Task<IResult> UpdateWebhook(
        Guid id,
        Guid webhookId,
        WebhookRequest request,
        HttpContext context,
        EqlioDbContext db,
        SecretProtector secrets,
        WebhookClient client,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var hook = await db.Webhooks.FirstOrDefaultAsync(h => h.Id == webhookId && h.ProjectId == id, cancellationToken);
        if (hook is null)
        {
            return Results.NotFound();
        }

        var (valid, errors) = await request.ValidateAsync(isNew: false, client, cancellationToken);
        if (valid is null)
        {
            return Results.ValidationProblem(errors);
        }

        hook.Url = valid.Url;
        hook.Events = valid.Events;
        hook.Enabled = valid.Enabled;
        if (valid.Secret is { } secret)
        {
            hook.SecretCipher = secrets.Protect(secret, SecretProtector.WebhookSecret);
        }

        hook.UpdatedAt = time.GetUtcNow();
        db.Record(context, SecurityEventKind.WebhookChanged, WebhookHost(hook.Url) + (valid.Secret is null ? string.Empty : " (secret changed)"), projectId: id);
        await db.SaveChangesAsync(cancellationToken);
        var last = await db.WebhookDeliveries.AsNoTracking()
            .Where(delivery => delivery.WebhookId == hook.Id)
            .OrderByDescending(delivery => delivery.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(WebhookDto.From(hook, secrets, last));
    }

    private static async Task<IResult> DeleteWebhook(Guid id, Guid webhookId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var url = await db.Webhooks.Where(h => h.Id == webhookId && h.ProjectId == id).Select(h => h.Url).FirstOrDefaultAsync(cancellationToken);
        var deleted = await db.Webhooks.Where(h => h.Id == webhookId && h.ProjectId == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        db.Record(context, SecurityEventKind.WebhookDeleted, url is null ? null : WebhookHost(url), projectId: id);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Only the host of a webhook goes into the security log: its path or query may hold a secret.</summary>
    private static string WebhookHost(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : string.Empty;

    private static async Task<IResult> TestWebhook(
        Guid id, Guid webhookId, EqlioDbContext db, WebhookDeliverer deliverer, TimeProvider time, CancellationToken cancellationToken)
    {
        var hook = await db.Webhooks.AsNoTracking().FirstOrDefaultAsync(h => h.Id == webhookId && h.ProjectId == id, cancellationToken);
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (hook is null || project is null)
        {
            return Results.NotFound();
        }

        var now = time.GetUtcNow();
        var ping = WebhookEvents.ForPing(project, now);
        var delivery = new WebhookDelivery
        {
            Id = Guid.CreateVersion7(),
            WebhookId = hook.Id,
            Event = ping.Type,
            CreatedAt = now,
            Payload = string.Empty,
        };
        delivery.Payload = ping.Serialize(delivery.Id);

        // A test is tried once, even when turned off, so the address can be checked before events are sent to it.
        var result = await deliverer.AttemptAsync(new Webhook
        {
            Id = hook.Id,
            ProjectId = hook.ProjectId,
            Url = hook.Url,
            SecretCipher = hook.SecretCipher,
            Events = hook.Events,
            Enabled = true,
        }, delivery, cancellationToken);
        if (!result.Succeeded)
        {
            delivery.Status = WebhookDeliveryStatus.Failed;
        }

        db.WebhookDeliveries.Add(delivery);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(WebhookDeliveryDto.From(delivery));
    }

    private static async Task<IResult> ListDeliveries(Guid id, Guid webhookId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Webhooks.AnyAsync(h => h.Id == webhookId && h.ProjectId == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var deliveries = await db.WebhookDeliveries.AsNoTracking()
            .Where(delivery => delivery.WebhookId == webhookId)
            .OrderByDescending(delivery => delivery.CreatedAt)
            .ThenByDescending(delivery => delivery.Id)
            .Take(DeliveryListLimit)
            .ToListAsync(cancellationToken);
        return Results.Ok(deliveries.Select(WebhookDeliveryDto.From).ToList());
    }
}

/// <param name="MailConfigured">A mail server is set; without one the interface hides the e-mail settings and none is sent.</param>
/// <param name="Saved">The rules have been saved; until then the defaults below are shown and nothing is sent.</param>
/// <param name="NewIssues">critical, serious, or null for no alert on new issues.</param>
/// <param name="ScoreDrop">The points the score must fall by to send an alert; null for never.</param>
public record ProjectAlertsDto(bool MailConfigured, bool Saved, IReadOnlyList<string> Recipients, string? NewIssues, bool ScanFailed, int? ScoreDrop)
{
    public static ProjectAlertsDto From(ProjectAlerts? alerts, bool mailConfigured)
    {
        var shown = alerts ?? new ProjectAlerts();
        return new ProjectAlertsDto(mailConfigured, alerts is not null, shown.Recipients, shown.NewIssues, shown.ScanFailed, shown.ScoreDrop);
    }
}

/// <param name="NewIssues">critical, serious, or null (or empty) for none.</param>
/// <param name="ScoreDrop">1 to 100 points, or null for never.</param>
public record ProjectAlertsRequest(IReadOnlyList<string>? Recipients, string? NewIssues, bool? ScanFailed, int? ScoreDrop)
{
    public bool TryValidate(out ProjectAlerts alerts, out Dictionary<string, string[]> errors)
    {
        errors = [];
        alerts = null!;

        var recipients = new List<string>();
        foreach (var raw in Recipients ?? [])
        {
            var address = raw?.Trim() ?? string.Empty;
            if (address.Length == 0)
            {
                continue;
            }

            if (!MailSettingsRequest.IsAddress(address))
            {
                errors["recipients"] = [$"'{address}' is not an e-mail address."];
                break;
            }

            if (!recipients.Contains(address, StringComparer.OrdinalIgnoreCase))
            {
                recipients.Add(address);
            }
        }

        if (recipients.Count > ProjectAlerts.MaxRecipients)
        {
            errors["recipients"] = [$"Use at most {ProjectAlerts.MaxRecipients} addresses."];
        }

        var newIssues = string.IsNullOrWhiteSpace(NewIssues) ? null : NewIssues.Trim();
        if (newIssues is not null && !AlertRules.Severities.Contains(newIssues))
        {
            errors["newIssues"] = [$"Choose one of: {string.Join(", ", AlertRules.Severities)}, or leave it empty."];
        }

        if (ScoreDrop is < 1 or > ProjectAlerts.MaxScoreDrop)
        {
            errors["scoreDrop"] = [$"Use 1 to {ProjectAlerts.MaxScoreDrop} points, or leave it empty."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        alerts = new ProjectAlerts { Recipients = recipients, NewIssues = newIssues, ScanFailed = ScanFailed ?? false, ScoreDrop = ScoreDrop };
        return true;
    }
}

/// <summary>
/// The body of create and update. <see cref="Secret"/> is needed to create a webhook; on update, left out (or null) it
/// keeps the stored one.
/// </summary>
/// <param name="Events">Any of scan.completed, scan.failed, issues.new, issues.fixed; at least one.</param>
/// <param name="Enabled">Whether events are sent; true when left out.</param>
public record WebhookRequest(string? Url, string? Secret, IReadOnlyList<string>? Events, bool? Enabled)
{
    public sealed record Valid(string Url, string? Secret, WebhookEventTypes Events, bool Enabled);

    public async Task<(Valid? Valid, Dictionary<string, string[]> Errors)> ValidateAsync(
        bool isNew, WebhookClient client, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        var url = Url?.Trim() ?? string.Empty;
        if (url.Length is 0 or > Webhook.UrlMaxLength ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            uri.UserInfo.Length > 0 || uri.Fragment.Length > 0)
        {
            errors["url"] = ["Enter a full http or https address without a user name or fragment."];
        }
        else if (await client.CheckAsync(url, cancellationToken) is { } refused)
        {
            errors["url"] = [refused];
        }

        if (Secret is null)
        {
            if (isNew)
            {
                errors["secret"] = [$"Enter a secret of at least {Webhook.SecretMinLength} characters."];
            }
        }
        else if (Secret.Length is < Webhook.SecretMinLength or > Webhook.SecretMaxLength || Secret.Any(char.IsControl) || Secret.Trim() != Secret)
        {
            errors["secret"] = [$"Use {Webhook.SecretMinLength} to {Webhook.SecretMaxLength} characters, without spaces at either end or line breaks."];
        }

        var events = WebhookEventTypes.None;
        foreach (var name in Events ?? [])
        {
            if (WebhookEvents.Names.TryGetValue(name?.Trim() ?? string.Empty, out var type))
            {
                events |= type;
            }
            else
            {
                errors["events"] = [$"Choose from: {string.Join(", ", WebhookEvents.Names.Keys)}."];
                break;
            }
        }

        if (events == WebhookEventTypes.None && !errors.ContainsKey("events"))
        {
            errors["events"] = ["Choose at least one event."];
        }

        return errors.Count > 0 ? (null, errors) : (new Valid(url, Secret, events, Enabled ?? true), errors);
    }
}

/// <param name="Events">The events it is sent, by their names on the wire.</param>
/// <param name="SecretUnreadable">The stored secret cannot be decrypted (the key ring was lost); a new one must be entered. The secret itself is never sent back.</param>
/// <param name="LastDelivery">The most recent delivery; empty while there has been none.</param>
public record WebhookDto(
    Guid Id,
    string Url,
    IReadOnlyList<string> Events,
    bool Enabled,
    bool SecretUnreadable,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    WebhookDeliveryDto? LastDelivery)
{
    public static WebhookDto From(Webhook hook, SecretProtector secrets, WebhookDelivery? last) => new(
        hook.Id,
        hook.Url,
        WebhookEvents.ToNames(hook.Events),
        hook.Enabled,
        secrets.TryUnprotect(hook.SecretCipher, SecretProtector.WebhookSecret) is null,
        hook.CreatedAt,
        hook.UpdatedAt,
        last is null ? null : WebhookDeliveryDto.From(last));
}

/// <param name="Event">scan.completed, scan.failed, issues.new, issues.fixed or ping.</param>
/// <param name="Status">pending (waiting for an attempt), succeeded, or failed (no more attempts).</param>
/// <param name="ResponseStatus">The receiver's HTTP status at the last attempt; empty when it did not answer.</param>
/// <param name="Error">Why the last attempt failed, in English.</param>
public record WebhookDeliveryDto(
    Guid Id,
    string Event,
    Guid? ScanId,
    WebhookDeliveryStatus Status,
    int Attempts,
    int? ResponseStatus,
    string? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    DateTimeOffset? NextAttemptAt)
{
    public static WebhookDeliveryDto From(WebhookDelivery delivery) => new(
        delivery.Id,
        delivery.Event,
        delivery.ScanId,
        delivery.Status,
        delivery.Attempts,
        delivery.ResponseStatus,
        delivery.Error,
        delivery.CreatedAt,
        delivery.LastAttemptAt,
        delivery.NextAttemptAt);
}
