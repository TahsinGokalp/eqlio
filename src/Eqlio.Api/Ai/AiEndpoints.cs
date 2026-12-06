using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <summary>
/// AI providers, the model of each task, and usage. API keys are accepted but never sent back: a provider only says
/// whether it has one.
/// </summary>
public static class AiEndpoints
{
    public static void MapAiEndpoints(this RouteGroupBuilder api)
    {
        var ai = api.MapGroup("/ai");
        ai.WithTags("AI");
        ai.MapGet("/", Settings).RequireRole(UserRole.Admin)
            .WithSummary("AI providers (without their keys) and the model of each task")
            .Produces<AiSettingsDto>();
        ai.MapGet("/status", Status)
            .WithSummary("Which AI tasks have a model")
            .Produces<AiStatusDto>();
        ai.MapPost("/providers", CreateProvider).RequireRole(UserRole.Admin)
            .WithSummary("Add an AI provider")
            .Produces<AiProviderDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        ai.MapPut("/providers/{id:guid}", UpdateProvider).RequireRole(UserRole.Admin)
            .WithSummary("Replace a provider's settings; the key is kept unless apiKey is given")
            .Produces<AiProviderDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        ai.MapDelete("/providers/{id:guid}", DeleteProvider).RequireRole(UserRole.Admin)
            .WithSummary("Delete a provider; the tasks that used it are switched off")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        ai.MapPost("/providers/{id:guid}/test", TestProvider).RequireRole(UserRole.Admin)
            .WithSummary("Test the connection to a provider, and optionally a model")
            .Produces<Eqlio.Core.Ai.AiTestResult>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        ai.MapPut("/tasks", SetTasks).RequireRole(UserRole.Admin)
            .WithSummary("Set the model of every AI task")
            .Produces<AiSettingsDto>()
            .ProducesValidationProblem();
        ai.MapGet("/usage", Usage).RequireRole(UserRole.Admin)
            .WithSummary("Requests, failures and tokens per provider, task and model")
            .Produces<AiUsageDto>()
            .ProducesValidationProblem();
    }

    private static async Task<IResult> Settings(EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken) =>
        Results.Ok(await SettingsAsync(db, secrets, cancellationToken));

    /// <summary>Which tasks have a model; the interface hides the features of the others.</summary>
    private static async Task<IResult> Status(AiService ai, CancellationToken cancellationToken)
    {
        var enabled = await ai.EnabledTasksAsync(cancellationToken);
        return Results.Ok(new AiStatusDto(
            enabled.Count > 0,
            Enum.GetValues<AiTask>().ToDictionary(AiTaskNames.Name, enabled.Contains)));
    }

    private static async Task<IResult> CreateProvider(
        AiProviderRequest request, HttpContext context, EqlioDbContext db, SecretProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(isNew: true, out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await NameTakenAsync(db, valid.Name, null, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Another provider has this name."] });
        }

        var now = time.GetUtcNow();
        var provider = new AiProvider
        {
            Id = Guid.CreateVersion7(),
            Name = valid.Name,
            BaseUrl = valid.BaseUrl,
            CreatedAt = now,
        };
        valid.ApplyTo(provider, secrets, now);
        db.AiProviders.Add(provider);
        db.Record(context, SecurityEventKind.AiProviderCreated, provider.Name);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/ai/providers/{provider.Id}", AiProviderDto.From(provider, secrets));
    }

    private static async Task<IResult> UpdateProvider(
        Guid id, AiProviderRequest request, HttpContext context, EqlioDbContext db, SecretProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        var provider = await db.AiProviders.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (provider is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(isNew: false, out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await NameTakenAsync(db, valid.Name, id, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Another provider has this name."] });
        }

        // A stored key is only ever sent to the address it was entered for: whoever moves the provider elsewhere has
        // to give the key again (or remove it), so a session or token cannot send the stored key to a server of its own.
        if (provider.ApiKeyCipher is not null && valid.KeyChange == ApiKeyChange.Keep
            && (provider.BaseUrl != valid.BaseUrl || provider.Kind != valid.Kind))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["apiKey"] = [AiProviderRequest.KeyAgainMessage],
            });
        }

        valid.ApplyTo(provider, secrets, time.GetUtcNow());
        db.Record(context, SecurityEventKind.AiProviderChanged, valid.KeyChange == ApiKeyChange.Keep ? provider.Name : $"{provider.Name} (API key {valid.KeyChange.ToString().ToLowerInvariant()}d)");
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(AiProviderDto.From(provider, secrets));
    }

    /// <summary>Deletes a provider; the tasks that used it are switched off. Usage keeps the provider's name.</summary>
    private static async Task<IResult> DeleteProvider(Guid id, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var name = await db.AiProviders.Where(p => p.Id == id).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken);
        var deleted = await db.AiProviders.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        db.Record(context, SecurityEventKind.AiProviderDeleted, name);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> TestProvider(
        Guid id, AiTestRequest? request, EqlioDbContext db, AiService ai, CancellationToken cancellationToken)
    {
        var provider = await db.AiProviders.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (provider is null)
        {
            return Results.NotFound();
        }

        var model = request?.Model?.Trim();
        if (model is { Length: > AiTaskModel.ModelMaxLength })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["model"] = [$"Use at most {AiTaskModel.ModelMaxLength} characters."],
            });
        }

        return Results.Ok(await ai.TestAsync(provider, model, cancellationToken));
    }

    /// <summary>
    /// Sets the model of every task at once: each task named with a provider and a model is switched on, each task
    /// left out or given <c>null</c> is switched off.
    /// </summary>
    private static async Task<IResult> SetTasks(
        Dictionary<string, AiTaskModelRequest?> request,
        EqlioDbContext db,
        SecretProtector secrets,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var chosen = new Dictionary<AiTask, (Guid ProviderId, string Model)>();
        var providerIds = (await db.AiProviders.Select(p => p.Id).ToListAsync(cancellationToken)).ToHashSet();

        foreach (var (key, value) in request)
        {
            if (!AiTaskNames.TryParse(key, out var task))
            {
                errors[key] = [$"Unknown task. Use one of: {string.Join(", ", AiTaskNames.All)}."];
                continue;
            }

            if (value is null)
            {
                continue;
            }

            if (value.ProviderId is not { } providerId || !providerIds.Contains(providerId))
            {
                errors[$"{key}.providerId"] = ["Choose a provider."];
            }

            var model = value.Model?.Trim() ?? string.Empty;
            if (model.Length == 0)
            {
                errors[$"{key}.model"] = ["Enter a model."];
            }
            else if (model.Length > AiTaskModel.ModelMaxLength)
            {
                errors[$"{key}.model"] = [$"Use at most {AiTaskModel.ModelMaxLength} characters."];
            }

            if (!errors.ContainsKey($"{key}.providerId") && !errors.ContainsKey($"{key}.model"))
            {
                chosen[task] = (value.ProviderId!.Value, model);
            }
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = time.GetUtcNow();
        var current = await db.AiTaskModels.ToListAsync(cancellationToken);
        foreach (var setting in current.Where(setting => !chosen.ContainsKey(setting.Task)))
        {
            db.AiTaskModels.Remove(setting);
        }

        foreach (var (task, (providerId, model)) in chosen)
        {
            var setting = current.FirstOrDefault(s => s.Task == task);
            if (setting is null)
            {
                db.AiTaskModels.Add(new AiTaskModel { Task = task, ProviderId = providerId, Model = model, UpdatedAt = now });
            }
            else if (setting.ProviderId != providerId || setting.Model != model)
            {
                setting.ProviderId = providerId;
                setting.Model = model;
                setting.UpdatedAt = now;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await SettingsAsync(db, secrets, cancellationToken));
    }

    /// <summary>Requests, failures and tokens of the last <paramref name="days"/> days (default 30), and the latest requests.</summary>
    private static async Task<IResult> Usage(int? days, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var span = days ?? 30;
        if (span is < 1 or > 365)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["days"] = ["Use 1 to 365."] });
        }

        var since = time.GetUtcNow().AddDays(-span);
        var rows = await db.AiUsages
            .AsNoTracking()
            .Where(u => u.StartedAt >= since)
            .GroupBy(u => new { u.ProviderId, u.ProviderName, u.Task, u.Model })
            .Select(g => new
            {
                g.Key.ProviderId,
                g.Key.ProviderName,
                g.Key.Task,
                g.Key.Model,
                Requests = g.Count(),
                Failures = g.Count(u => !u.Succeeded),
                InputTokens = g.Sum(u => (long?)u.InputTokens) ?? 0,
                OutputTokens = g.Sum(u => (long?)u.OutputTokens) ?? 0,
                LastAt = g.Max(u => u.StartedAt),
            })
            .ToListAsync(cancellationToken);

        var recent = await db.AiUsages
            .AsNoTracking()
            .OrderByDescending(u => u.StartedAt)
            .ThenByDescending(u => u.Id)
            .Take(20)
            .ToListAsync(cancellationToken);

        return Results.Ok(new AiUsageDto(
            since,
            [.. rows
                .OrderBy(r => r.ProviderName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(r => r.Task)
                .ThenBy(r => r.Model, StringComparer.Ordinal)
                .Select(r => new AiUsageTotal(
                    r.ProviderId, r.ProviderName, AiTaskNames.NameOrNull(r.Task), r.Model,
                    r.Requests, r.Failures, r.InputTokens, r.OutputTokens, r.LastAt))],
            [.. recent.Select(u => new AiUsageEntry(
                u.Id, u.ProviderId, u.ProviderName, AiTaskNames.NameOrNull(u.Task), u.Model, u.StartedAt,
                u.DurationMs, u.Attempts, u.Succeeded, u.InputTokens, u.OutputTokens, u.Error))]));
    }

    private static Task<bool> NameTakenAsync(EqlioDbContext db, string name, Guid? except, CancellationToken cancellationToken)
    {
        var lowered = name.ToLowerInvariant();
        return db.AiProviders.AnyAsync(p => p.Id != except && p.Name.ToLower() == lowered, cancellationToken);
    }

    private static async Task<AiSettingsDto> SettingsAsync(EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var providers = await db.AiProviders.AsNoTracking().OrderBy(p => p.Name).ToListAsync(cancellationToken);
        var models = await db.AiTaskModels.AsNoTracking().ToListAsync(cancellationToken);
        return new AiSettingsDto(
            models.Count > 0,
            [.. providers.Select(p => AiProviderDto.From(p, secrets))],
            [.. Enum.GetValues<AiTask>().Select(task =>
            {
                var model = models.FirstOrDefault(m => m.Task == task);
                return new AiTaskModelDto(AiTaskNames.Name(task), model?.ProviderId, model?.Model);
            })]);
    }
}

/// <summary>Task names as the API writes them.</summary>
public static class AiTaskNames
{
    public static IEnumerable<string> All => Enum.GetValues<AiTask>().Select(Name);

    public static string Name(AiTask task) => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(task.ToString());

    public static string? NameOrNull(AiTask? task) => task is { } value ? Name(value) : null;

    public static bool TryParse(string name, out AiTask task)
    {
        foreach (var value in Enum.GetValues<AiTask>())
        {
            if (Name(value) == name)
            {
                task = value;
                return true;
            }
        }

        task = default;
        return false;
    }
}

public record AiStatusDto(bool Enabled, IReadOnlyDictionary<string, bool> Tasks);

public record AiSettingsDto(bool Enabled, IReadOnlyList<AiProviderDto> Providers, IReadOnlyList<AiTaskModelDto> Tasks);

/// <param name="Task">Its name, such as <c>explain</c>.</param>
/// <param name="ProviderId">Null when the task is switched off.</param>
public record AiTaskModelDto(string Task, Guid? ProviderId, string? Model);

public record AiTaskModelRequest(Guid? ProviderId, string? Model);

public record AiTestRequest(string? Model);

/// <param name="HasApiKey">A key is stored. The key itself is never sent back.</param>
/// <param name="ApiKeyUnreadable">A key is stored but cannot be decrypted (the key ring was lost); it must be entered again.</param>
public record AiProviderDto(
    Guid Id,
    string Name,
    AiProviderKind Kind,
    string BaseUrl,
    bool HasApiKey,
    bool ApiKeyUnreadable,
    int TimeoutSeconds,
    int MaxRetries,
    int MaxConcurrency,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static AiProviderDto From(AiProvider provider, SecretProtector secrets) => new(
        provider.Id,
        provider.Name,
        provider.Kind,
        provider.BaseUrl,
        provider.ApiKeyCipher is not null,
        provider.ApiKeyCipher is { } cipher && secrets.TryUnprotect(cipher) is null,
        provider.TimeoutSeconds,
        provider.MaxRetries,
        provider.MaxConcurrency,
        provider.CreatedAt,
        provider.UpdatedAt);
}

public record AiUsageDto(DateTimeOffset Since, IReadOnlyList<AiUsageTotal> Totals, IReadOnlyList<AiUsageEntry> Recent);

/// <param name="Task">Null for connection tests.</param>
public record AiUsageTotal(
    Guid? ProviderId,
    string ProviderName,
    string? Task,
    string? Model,
    int Requests,
    int Failures,
    long InputTokens,
    long OutputTokens,
    DateTimeOffset LastAt);

public record AiUsageEntry(
    long Id,
    Guid? ProviderId,
    string ProviderName,
    string? Task,
    string? Model,
    DateTimeOffset StartedAt,
    int DurationMs,
    int Attempts,
    bool Succeeded,
    int? InputTokens,
    int? OutputTokens,
    string? Error);
