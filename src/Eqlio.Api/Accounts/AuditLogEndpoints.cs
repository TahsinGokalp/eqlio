using System.Globalization;
using System.Text;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>
/// The audit log: who changed what and when (see <c>docs/audit-log.md</c>). Administrators and owners read it, filter
/// it and download it as CSV, and set how long it is kept. There is deliberately no endpoint that changes or deletes
/// an entry; entries go only when the nightly clean-up finds them older than the retention period.
/// </summary>
public static class AuditLogEndpoints
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    /// <summary>The most rows one CSV download holds.</summary>
    public const int MaxCsvRows = 100_000;

    public static void MapAuditLogEndpoints(this RouteGroupBuilder api)
    {
        var log = api.MapGroup("/audit-log").WithTags("Audit log").RequireRole(UserRole.Admin);
        log.MapGet("", List)
            .WithSummary("Audit log entries, newest first, filtered by actor, event kinds and time")
            .WithQuery(Filters.Concat([
                ("page", "Page number, from 1"),
                ("pageSize", $"Entries per page, 1 to {MaxPageSize} (default {DefaultPageSize})"),
            ]).ToArray())
            .Produces<AuditLogPageDto>()
            .ProducesValidationProblem();
        log.MapGet("/csv", Csv)
            .WithSummary($"The filtered audit log as CSV, newest first (at most {MaxCsvRows} rows)")
            .WithQuery(Filters.Concat([("delimiter", "comma (default) or semicolon")]).ToArray())
            .Produces(StatusCodes.Status200OK, contentType: IssueCsv.ContentType)
            .ProducesValidationProblem();
        log.MapGet("/actors", Actors)
            .WithSummary("Everyone who appears as the actor of an entry, by e-mail address")
            .Produces<IReadOnlyList<string>>();
        log.MapGet("/settings", GetSettings)
            .WithSummary("How long entries are kept and whether they keep IP addresses")
            .Produces<AuditLogSettingsDto>();
        log.MapPut("/settings", UpdateSettings)
            .WithSummary($"Set how long entries are kept ({AuditLogSettings.MinKeepDays} to {AuditLogSettings.MaxKeepDays} days) and whether they keep IP addresses")
            .Produces<AuditLogSettingsDto>()
            .ProducesValidationProblem();
    }

    private static readonly (string Name, string Description)[] Filters =
    [
        ("actor", "Only entries by this e-mail address"),
        ("kind", "Only these event kinds, separated by commas"),
        ("from", "Only entries at or after this time (ISO 8601)"),
        ("to", "Only entries before this time (ISO 8601)"),
    ];

    private static async Task<IResult> List(HttpRequest request, EqlioDbContext db, int? page, int? pageSize, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var query = Filter(db, request.Query, errors);
        if (page is < 1)
        {
            errors["page"] = ["Use a page number from 1."];
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            errors["pageSize"] = [$"Use 1 to {MaxPageSize} entries per page."];
        }

        if (errors.Count > 0 || query is null)
        {
            return Results.ValidationProblem(errors);
        }

        var size = pageSize ?? DefaultPageSize;
        var number = page ?? 1;
        var total = await query.CountAsync(cancellationToken);
        var items = await Project(db, query.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).Skip((number - 1) * size).Take(size))
            .ToListAsync(cancellationToken);
        return Results.Ok(new AuditLogPageDto(items, total, number, size));
    }

    private static IResult Csv(HttpRequest request, EqlioDbContext db)
    {
        var errors = new Dictionary<string, string[]>();
        var query = Filter(db, request.Query, errors);
        var delimiterName = request.Query["delimiter"].ToString();
        if (delimiterName is not ("" or "comma" or "semicolon"))
        {
            errors["delimiter"] = ["Use comma or semicolon."];
        }

        if (errors.Count > 0 || query is null)
        {
            return Results.ValidationProblem(errors);
        }

        var delimiter = delimiterName == "semicolon" ? ';' : ',';
        var rows = Project(db, query.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).Take(MaxCsvRows));
        var name = $"eqlio-audit-log-{DateTimeOffset.UtcNow:yyyy-MM-dd}.csv";
        return Results.Stream(
            async stream =>
            {
                // The byte order mark tells spreadsheets the file is UTF-8.
                await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), 64 * 1024);
                await writer.WriteAsync(IssueCsv.Row(CsvHeader, delimiter));
                await foreach (var entry in rows.AsAsyncEnumerable().WithCancellation(request.HttpContext.RequestAborted))
                {
                    await writer.WriteAsync(IssueCsv.Row(CsvCells(entry), delimiter));
                }

                await writer.FlushAsync(request.HttpContext.RequestAborted);
            },
            IssueCsv.ContentType,
            name);
    }

    public static readonly IReadOnlyList<string> CsvHeader =
    [
        "id", "at_utc", "kind", "actor", "token", "ip_address", "target_user", "project_id", "project", "record_type", "record_id",
        "detail", "before", "after",
    ];

    private static IReadOnlyList<string> CsvCells(AuditLogEntryDto entry) =>
    [
        entry.Id.ToString(CultureInfo.InvariantCulture),
        entry.At.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        KindName(entry.Kind),
        entry.ActorEmail ?? string.Empty,
        entry.ActorTokenName ?? string.Empty,
        entry.IpAddress ?? string.Empty,
        entry.TargetEmail ?? string.Empty,
        entry.ProjectId?.ToString() ?? string.Empty,
        entry.ProjectName ?? string.Empty,
        entry.RecordType ?? string.Empty,
        entry.RecordId ?? string.Empty,
        entry.Detail ?? string.Empty,
        entry.Before ?? string.Empty,
        entry.After ?? string.Empty,
    ];

    /// <summary>The kind as the API writes it in JSON: camel case.</summary>
    public static string KindName(SecurityEventKind kind)
    {
        var name = kind.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    private static IQueryable<SecurityEvent>? Filter(EqlioDbContext db, IQueryCollection query, Dictionary<string, string[]> errors)
    {
        IQueryable<SecurityEvent> entries = db.SecurityEvents.AsNoTracking();
        if (query["actor"].ToString().Trim() is { Length: > 0 } actor)
        {
            var lowered = actor.ToLowerInvariant();
            entries = entries.Where(e => e.ActorEmail != null && e.ActorEmail.ToLower() == lowered);
        }

        if (query["kind"].ToString() is { Length: > 0 } kindText)
        {
            var kinds = new List<SecurityEventKind>();
            foreach (var part in kindText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Enum.TryParse<SecurityEventKind>(part, ignoreCase: true, out var kind) && Enum.IsDefined(kind) && !int.TryParse(part, out _))
                {
                    kinds.Add(kind);
                }
                else
                {
                    errors["kind"] = [$"Unknown event kind: {part}."];
                }
            }

            entries = entries.Where(e => kinds.Contains(e.Kind));
        }

        if (Time(query, "from", errors) is { } from)
        {
            entries = entries.Where(e => e.At >= from);
        }

        if (Time(query, "to", errors) is { } to)
        {
            entries = entries.Where(e => e.At < to);
        }

        return errors.Count > 0 ? null : entries;
    }

    private static DateTimeOffset? Time(IQueryCollection query, string name, Dictionary<string, string[]> errors)
    {
        var text = query[name].ToString();
        if (text.Length == 0)
        {
            return null;
        }

        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value))
        {
            return value.ToUniversalTime();
        }

        errors[name] = ["Use a date and time in ISO 8601, for example 2026-12-06T00:00:00Z."];
        return null;
    }

    private static IQueryable<AuditLogEntryDto> Project(EqlioDbContext db, IQueryable<SecurityEvent> entries) =>
        entries.Select(e => new AuditLogEntryDto(
            e.Id,
            e.At,
            e.Kind,
            e.ActorEmail,
            e.ActorTokenName,
            e.IpAddress,
            e.TargetEmail,
            e.ProjectId,
            db.Projects.Where(p => p.Id == e.ProjectId).Select(p => p.Name).FirstOrDefault(),
            e.RecordType,
            e.RecordId,
            e.Detail,
            e.Before,
            e.After));

    private static async Task<IResult> Actors(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var actors = await db.SecurityEvents
            .AsNoTracking()
            .Where(e => e.ActorEmail != null)
            .Select(e => e.ActorEmail!)
            .Distinct()
            .OrderBy(email => email)
            .Take(1000)
            .ToListAsync(cancellationToken);
        return Results.Ok(actors);
    }

    private static async Task<IResult> GetSettings(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var settings = (await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken))?.AuditLog ?? new AuditLogSettings();
        return Results.Ok(AuditLogSettingsDto.From(settings));
    }

    private static async Task<IResult> UpdateSettings(
        AuditLogSettingsDto request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        if (request.KeepDays is < AuditLogSettings.MinKeepDays or > AuditLogSettings.MaxKeepDays)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["keepDays"] = [$"Enter a whole number from {AuditLogSettings.MinKeepDays} to {AuditLogSettings.MaxKeepDays}."],
            });
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        var next = new AuditLogSettings { KeepDays = request.KeepDays, StoreIpAddresses = request.StoreIpAddresses };
        var changes = AuditChanges.Compare(settings.AuditLog, next);
        settings.AuditLog = next;
        settings.UpdatedAt = time.GetUtcNow();
        if (changes.After is not null)
        {
            // Recorded with the new setting: once addresses are turned off, this entry keeps none either.
            var entry = db.Record(context, SecurityEventKind.AuditLogSettingsChanged, recordType: "settings", recordId: "auditLog", changes: changes);
            if (!next.StoreIpAddresses)
            {
                entry.IpAddress = null;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(AuditLogSettingsDto.From(next));
    }
}

/// <param name="ActorEmail">Who made the change or signed in; empty for a failed sign-in and the server's own commands.</param>
/// <param name="ActorTokenName">The API token the change was made with; empty for a session.</param>
/// <param name="IpAddress">The client's address; empty when the audit log keeps no addresses.</param>
/// <param name="TargetEmail">The user the entry is about, or the address typed in a failed sign-in.</param>
/// <param name="ProjectName">The project's current name; empty once it is deleted (the detail keeps the name).</param>
/// <param name="RecordType">The kind of record the entry is about, for example project, scan, audit, apiToken or user.</param>
/// <param name="Detail">What changed, in English; never a secret.</param>
/// <param name="Before">The changed fields as they were, as a JSON object; secret values are masked.</param>
/// <param name="After">The changed fields as they are now, as a JSON object; secret values are masked.</param>
public record AuditLogEntryDto(
    long Id,
    DateTimeOffset At,
    SecurityEventKind Kind,
    string? ActorEmail,
    string? ActorTokenName,
    string? IpAddress,
    string? TargetEmail,
    Guid? ProjectId,
    string? ProjectName,
    string? RecordType,
    string? RecordId,
    string? Detail,
    string? Before,
    string? After);

public record AuditLogPageDto(IReadOnlyList<AuditLogEntryDto> Items, int Total, int Page, int PageSize);

/// <param name="KeepDays">Entries older than this many days are removed by the nightly clean-up.</param>
/// <param name="StoreIpAddresses">Whether new entries keep the client's IP address.</param>
public record AuditLogSettingsDto(int KeepDays, bool StoreIpAddresses)
{
    public static AuditLogSettingsDto From(AuditLogSettings settings) => new(settings.KeepDays, settings.StoreIpAddresses);
}
