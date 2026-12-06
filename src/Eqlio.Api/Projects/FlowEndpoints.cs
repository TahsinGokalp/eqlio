using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Eqlio.Core.Flows;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Projects;

/// <summary>
/// Scripted user flows of a project: a sign-in flow that signs in by the site's form before each scan, and journeys
/// that check each page state they reach. Secret values are stored encrypted and never sent back.
/// </summary>
public static class FlowEndpoints
{
    public static void MapFlowEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/projects/{id:guid}/flows").WithTags("Projects");

        group.MapGet("/", List)
            .WithSummary("The project's user flows, the sign-in flow first")
            .Produces<IReadOnlyList<FlowDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", Create).RequireRole(UserRole.Admin)
            .WithSummary("Add a user flow: a declarative list of steps (goto, click, fill, select, wait, scan)")
            .Produces<FlowDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/{flowId:guid}", Show)
            .WithSummary("A user flow with the result of its latest run; never the values of its secrets")
            .Produces<FlowDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/{flowId:guid}", Update).RequireRole(UserRole.Admin)
            .WithSummary("Replace a user flow's name, kind, steps and secrets. A secret's value left out keeps the stored one")
            .Produces<FlowDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{flowId:guid}", Delete).RequireRole(UserRole.Admin)
            .WithSummary("Delete a user flow; the scans it ran stay")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/{flowId:guid}/run", Run)
            .WithSummary("Run a user flow as a scan: a journey checks its page states, a sign-in flow signs in and checks the session on the home address")
            .Produces<ScanSummary>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(Guid id, EqlioDbContext db, SiteCredentialProtector secrets, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var flows = await db.UserFlows.AsNoTracking()
            .Where(flow => flow.ProjectId == id)
            .OrderBy(flow => flow.Kind == UserFlowKind.SignIn ? 0 : 1)
            .ThenBy(flow => flow.CreatedAt)
            .ToListAsync(cancellationToken);
        var runs = await LastRunsAsync(db, [.. flows.Select(flow => flow.Id)], cancellationToken);
        return Results.Ok(flows.Select(flow => FlowDto.From(flow, project, secrets, runs.GetValueOrDefault(flow.Id))).ToList());
    }

    private static async Task<IResult> Show(Guid id, Guid flowId, EqlioDbContext db, SiteCredentialProtector secrets, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        var flow = await db.UserFlows.AsNoTracking().FirstOrDefaultAsync(flow => flow.Id == flowId && flow.ProjectId == id, cancellationToken);
        if (project is null || flow is null)
        {
            return Results.NotFound();
        }

        var runs = await LastRunsAsync(db, [flow.Id], cancellationToken);
        return Results.Ok(FlowDto.From(flow, project, secrets, runs.GetValueOrDefault(flow.Id)));
    }

    private static async Task<IResult> Create(
        Guid id, FlowRequest request, HttpContext context, EqlioDbContext db, SiteCredentialProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var count = await db.UserFlows.CountAsync(flow => flow.ProjectId == id, cancellationToken);
        if (count >= FlowRules.MaxFlowsPerProject)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["flows"] = [$"A project has at most {FlowRules.MaxFlowsPerProject} flows."],
            });
        }

        var now = time.GetUtcNow();
        var flow = new UserFlow { Id = Guid.CreateVersion7(), ProjectId = id, Name = string.Empty, CreatedAt = now };
        var errors = await ApplyAsync(request, flow, project, null, db, secrets, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        flow.UpdatedAt = now;
        db.UserFlows.Add(flow);
        db.Record(context, SecurityEventKind.FlowCreated, flow.Name, projectId: id, recordType: "flow", recordId: flow.Id.ToString(),
            changes: (null, AuditChanges.Snapshot(AuditFields(flow))));
        if (flow.SecretsCipher is not null)
        {
            db.Record(context, SecurityEventKind.FlowSecretsChanged, flow.Name, projectId: id);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/flows/{flow.Id}", FlowDto.From(flow, project, secrets, null));
    }

    private static async Task<IResult> Update(
        Guid id, Guid flowId, FlowRequest request, HttpContext context, EqlioDbContext db, SiteCredentialProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        var flow = await db.UserFlows.FirstOrDefaultAsync(flow => flow.Id == flowId && flow.ProjectId == id, cancellationToken);
        if (project is null || flow is null)
        {
            return Results.NotFound();
        }

        // Stored values are only kept for the site they were entered for, as the sign-in details are.
        var origin = ScanUrl.Origin(project.BaseUrl);
        var stored = flow.SecretsCipher is { } cipher && flow.SecretsOrigin == origin ? secrets.TryUnprotectFlow(cipher) : null;
        var before = System.Text.Json.JsonSerializer.SerializeToNode(AuditFields(flow), System.Text.Json.JsonSerializerOptions.Web);
        var errors = await ApplyAsync(request, flow, project, stored, db, secrets, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        flow.UpdatedAt = time.GetUtcNow();
        var changes = AuditChanges.Compare(before, AuditFields(flow));
        if (changes.After is not null || changes.Before is not null)
        {
            db.Record(context, SecurityEventKind.FlowChanged, flow.Name, projectId: id, recordType: "flow", recordId: flow.Id.ToString(), changes: changes);
        }

        if (db.Entry(flow).Property(f => f.SecretsCipher).IsModified)
        {
            db.Record(context, SecurityEventKind.FlowSecretsChanged, flow.Name, projectId: id);
        }

        await db.SaveChangesAsync(cancellationToken);
        var runs = await LastRunsAsync(db, [flow.Id], cancellationToken);
        return Results.Ok(FlowDto.From(flow, project, secrets, runs.GetValueOrDefault(flow.Id)));
    }

    private static async Task<IResult> Delete(Guid id, Guid flowId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var flow = await db.UserFlows.FirstOrDefaultAsync(flow => flow.Id == flowId && flow.ProjectId == id, cancellationToken);
        if (flow is null)
        {
            return Results.NotFound();
        }

        db.UserFlows.Remove(flow);
        db.Record(context, SecurityEventKind.FlowDeleted, flow.Name, projectId: id, recordType: "flow", recordId: flow.Id.ToString(),
            changes: (AuditChanges.Snapshot(AuditFields(flow)), null));
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    /// <summary>The fields of a flow the audit log compares; the secrets themselves are never part of them.</summary>
    private static object AuditFields(UserFlow flow) =>
        new { flow.Name, Kind = flow.Kind.ToString(), flow.Steps, SecretNames = flow.SecretNames.ToList() };

    private static async Task<IResult> Run(Guid id, Guid flowId, EqlioDbContext db, IBackgroundJobClient jobs, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        var flow = await db.UserFlows.AsNoTracking().FirstOrDefaultAsync(flow => flow.Id == flowId && flow.ProjectId == id, cancellationToken);
        if (project is null || flow is null)
        {
            return Results.NotFound();
        }

        var first = flow.Steps.FirstOrDefault(step => step.Action == FlowAction.Goto);
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = FlowRules.Resolve(first?.Url, project.BaseUrl) ?? project.BaseUrl,
            Mode = ScanMode.Flow,
            FlowId = flow.Id,
            FlowName = flow.Name,
            Settings = project.Settings.Copy(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(scan);
        await db.SaveChangesAsync(cancellationToken);
        ScheduledScans.EnqueueScan(jobs, scan.Id, scan.Trigger);

        return Results.Created($"/api/scans/{scan.Id}", ScanSummary.From(scan, project, issueCount: 0, needsReviewCount: 0, pageCount: 0, pagesDone: 0));
    }

    /// <summary>Checks the request and writes it into <paramref name="flow"/>; returns the errors per field.</summary>
    private static async Task<Dictionary<string, string[]>> ApplyAsync(
        FlowRequest request,
        UserFlow flow,
        Project project,
        FlowSecrets? stored,
        EqlioDbContext db,
        SiteCredentialProtector secrets,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > FlowRules.NameMaxLength)
        {
            errors["name"] = [$"Enter a name of at most {FlowRules.NameMaxLength} characters."];
        }

        UserFlowKind kind = default;
        if (string.IsNullOrWhiteSpace(request.Kind) || !Enum.TryParse(request.Kind.Trim(), ignoreCase: true, out kind) || !Enum.IsDefined(kind))
        {
            errors["kind"] = ["Choose one of: signIn, journey."];
        }
        else if (kind == UserFlowKind.SignIn &&
                 await db.UserFlows.AnyAsync(other => other.ProjectId == project.Id && other.Kind == UserFlowKind.SignIn && other.Id != flow.Id, cancellationToken))
        {
            errors["kind"] = ["The project has a sign-in flow already."];
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var secretRequests = request.Secrets ?? [];
        if (secretRequests.Count > FlowRules.MaxSecrets)
        {
            errors["secrets"] = [$"Use at most {FlowRules.MaxSecrets} secrets."];
        }
        else
        {
            for (var index = 0; index < secretRequests.Count; index++)
            {
                var secret = secretRequests[index];
                var secretName = secret?.Name?.Trim() ?? string.Empty;
                if (!FlowRules.IsSecretName(secretName))
                {
                    errors[$"secrets[{index}].name"] = [$"Start with a letter and use letters, digits, _ and -, at most {FlowRules.SecretNameMaxLength} characters."];
                    continue;
                }

                if (values.ContainsKey(secretName))
                {
                    errors[$"secrets[{index}].name"] = ["Each secret has a name of its own."];
                    continue;
                }

                if (secret!.Value is null)
                {
                    if (stored?.Values.GetValueOrDefault(secretName) is { } kept)
                    {
                        values[secretName] = kept;
                    }
                    else
                    {
                        errors[$"secrets[{index}].value"] = ["Enter the value."];
                    }
                }
                else if (secret.Value.Length is 0 or > FlowRules.SecretValueMaxLength)
                {
                    errors[$"secrets[{index}].value"] = [$"Enter a value of at most {FlowRules.SecretValueMaxLength} characters."];
                }
                else
                {
                    values[secretName] = secret.Value;
                }
            }
        }

        var steps = FlowRules.Validate(kind, request.Steps, values.Keys, errors);
        if (errors.Count > 0)
        {
            return errors;
        }

        flow.Name = name;
        flow.Kind = kind;
        flow.Steps = steps;
        flow.SecretNames = [.. values.Keys];
        flow.SecretsCipher = values.Count > 0 ? secrets.Protect(new FlowSecrets { Values = values }) : null;
        flow.SecretsOrigin = values.Count > 0 ? ScanUrl.Origin(project.BaseUrl) : null;
        return errors;
    }

    /// <summary>The latest scan of each flow.</summary>
    private static async Task<Dictionary<Guid, Scan>> LastRunsAsync(EqlioDbContext db, Guid[] flowIds, CancellationToken cancellationToken)
    {
        var scans = await db.Scans.AsNoTracking()
            .Where(scan => scan.FlowId != null && flowIds.Contains(scan.FlowId.Value))
            .GroupBy(scan => scan.FlowId)
            .Select(group => group.OrderByDescending(scan => scan.CreatedAt).First())
            .ToListAsync(cancellationToken);
        return scans.ToDictionary(scan => scan.FlowId!.Value);
    }
}

/// <summary>The body of create and update.</summary>
/// <param name="Kind"><c>signIn</c> or <c>journey</c>.</param>
/// <param name="Secrets">
/// Every secret of the flow, by name; a value left out (<c>null</c>) keeps the stored one. Secrets not listed are removed.
/// </param>
public record FlowRequest(string? Name, string? Kind, List<FlowStep?>? Steps, List<FlowSecretRequest?>? Secrets);

/// <param name="Value">The secret's value; left out to keep the stored one.</param>
public record FlowSecretRequest(string? Name, string? Value);

/// <summary>A user flow as the interface may know it: its secrets by name only.</summary>
/// <param name="SecretNames">The flow's secrets; their values are never sent back.</param>
/// <param name="SecretsOrigin">The only site the secrets are typed into.</param>
/// <param name="SecretsOriginMatches">False once the home address moved to another site: the secrets are not typed there, enter them again.</param>
/// <param name="SecretsUnreadable">The stored values cannot be read any more (the key ring was lost); enter them again.</param>
/// <param name="LastRun">The flow's latest scan, with how each step went; empty before it ran.</param>
public record FlowDto(
    Guid Id,
    string Name,
    UserFlowKind Kind,
    IReadOnlyList<FlowStep> Steps,
    IReadOnlyList<string> SecretNames,
    string? SecretsOrigin,
    bool SecretsOriginMatches,
    bool SecretsUnreadable,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    FlowRunDto? LastRun)
{
    public static FlowDto From(UserFlow flow, Project project, SiteCredentialProtector secrets, Scan? lastRun) =>
        new(
            flow.Id,
            flow.Name,
            flow.Kind,
            flow.Steps,
            flow.SecretNames,
            flow.SecretsOrigin,
            flow.SecretsOrigin is null || flow.SecretsOrigin == ScanUrl.Origin(project.BaseUrl),
            flow.SecretsCipher is { } cipher && secrets.TryUnprotectFlow(cipher) is null,
            flow.CreatedAt,
            flow.UpdatedAt,
            lastRun is null ? null : FlowRunDto.From(lastRun));
}

/// <summary>A scan a flow ran.</summary>
public record FlowRunDto(
    Guid ScanId,
    ScanStatus Status,
    ScanProblem? Problem,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<FlowStepResultDto> Steps)
{
    public static FlowRunDto From(Scan scan) =>
        new(
            scan.Id,
            scan.Status,
            scan.Problem,
            scan.CreatedAt,
            scan.FinishedAt,
            scan.FlowSteps?.Select((step, position) => FlowStepResultDto.From(step, position)).ToList() ?? []);
}
