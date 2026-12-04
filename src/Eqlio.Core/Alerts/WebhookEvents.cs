using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;

namespace Eqlio.Core.Alerts;

/// <summary>
/// The events a webhook is sent and their JSON bodies (schema version <see cref="SchemaVersion"/>, described in
/// <c>docs/webhooks.md</c>). A new optional field does not change the version; a removed or changed one does.
/// </summary>
public static class WebhookEvents
{
    public const int SchemaVersion = 1;

    public const string ScanCompleted = "scan.completed";
    public const string ScanFailed = "scan.failed";
    public const string IssuesNew = "issues.new";
    public const string IssuesFixed = "issues.fixed";

    /// <summary>Sent only when someone asks for a test; a webhook cannot subscribe to it.</summary>
    public const string Ping = "ping";

    /// <summary>The most issues one event lists; <c>issueCount</c> always gives them all.</summary>
    public const int MaxIssues = 100;

    public static readonly IReadOnlyDictionary<string, WebhookEventTypes> Names = new Dictionary<string, WebhookEventTypes>
    {
        [ScanCompleted] = WebhookEventTypes.ScanCompleted,
        [ScanFailed] = WebhookEventTypes.ScanFailed,
        [IssuesNew] = WebhookEventTypes.IssuesNew,
        [IssuesFixed] = WebhookEventTypes.IssuesFixed,
    };

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static IReadOnlyList<string> ToNames(WebhookEventTypes events) =>
        [.. Names.Where(pair => events.HasFlag(pair.Value)).Select(pair => pair.Key)];

    /// <summary>The events a finished scan gives, with their bodies (without the delivery id, which each delivery adds).</summary>
    public static IReadOnlyList<WebhookEvent> ForScan(ScanFacts facts, string? publicUrl, DateTimeOffset now)
    {
        var events = new List<WebhookEvent>();
        if (facts.Completed)
        {
            events.Add(Event(ScanCompleted, facts, publicUrl, now, null));
            if (facts.NewIssues.Count > 0)
            {
                events.Add(Event(IssuesNew, facts, publicUrl, now, facts.NewIssues));
            }

            if (facts.FixedIssues.Count > 0)
            {
                events.Add(Event(IssuesFixed, facts, publicUrl, now, facts.FixedIssues));
            }
        }
        else if (facts.Failed)
        {
            events.Add(Event(ScanFailed, facts, publicUrl, now, null));
        }

        return events;
    }

    /// <summary>A test event for a project's webhook; it names the project only.</summary>
    public static WebhookEvent ForPing(Projects.Project project, DateTimeOffset now) =>
        new(Ping, new Body(SchemaVersion, Ping, now, ProjectPart.From(project), null, null, null, null, null));

    private static WebhookEvent Event(string type, ScanFacts facts, string? publicUrl, DateTimeOffset now, IReadOnlyList<AlertIssue>? issues)
    {
        var scan = facts.Scan;
        var scanPart = new ScanPart(
            scan.Id,
            scan.Url,
            scan.Mode,
            scan.Trigger,
            scan.Status,
            scan.CreatedAt,
            scan.FinishedAt,
            facts.CheckedPages,
            ScorePart.From(facts.Score),
            facts.ComparedScanId,
            ScorePart.From(facts.PreviousScore),
            scan.Problem is { } problem ? new ProblemPart(problem.Code, problem.Message) : null,
            Link(publicUrl, $"/scans/{scan.Id}"));

        var changes = type == ScanCompleted && scan.ComparedAt is not null
            ? new ChangesPart(
                facts.NewIssues.Count(i => i.Change == ScanChangeKind.New),
                facts.NewIssues.Count(i => i.Change == ScanChangeKind.Reopened),
                facts.FixedIssues.Count)
            : null;

        var listed = issues?.Take(MaxIssues)
            .Select(issue => new IssuePart(
                issue.Id,
                issue.RuleId,
                issue.Impact,
                issue.Help,
                issue.Change,
                issue.Pages,
                Link(publicUrl, $"/issues/{issue.Id}")))
            .ToList();

        return new WebhookEvent(
            type,
            new Body(SchemaVersion, type, now, ProjectPart.From(facts.Project), scanPart, changes, listed, issues?.Count, issues is null ? null : issues.Count > MaxIssues));
    }

    private static string? Link(string? publicUrl, string path) => publicUrl is null ? null : publicUrl.TrimEnd('/') + path;

    /// <summary>The body of an event, before a delivery gives it its <c>id</c>.</summary>
    public sealed record Body(
        int SchemaVersion,
        string Type,
        DateTimeOffset CreatedAt,
        ProjectPart Project,
        ScanPart? Scan,
        ChangesPart? Changes,
        IReadOnlyList<IssuePart>? Issues,
        int? IssueCount,
        bool? Truncated);

    public sealed record ProjectPart(Guid Id, string Name, string BaseUrl)
    {
        public static ProjectPart From(Projects.Project project) => new(project.Id, project.Name, project.BaseUrl);
    }

    public sealed record ScanPart(
        Guid Id,
        string Url,
        ScanMode Mode,
        ScanTrigger Trigger,
        ScanStatus Status,
        DateTimeOffset CreatedAt,
        DateTimeOffset? FinishedAt,
        int CheckedPages,
        ScorePart? Score,
        Guid? ComparedScanId,
        ScorePart? ComparedScore,
        ProblemPart? Problem,
        string? Link);

    public sealed record ScorePart(int? Value, int Version)
    {
        public static ScorePart? From(ScanScore? score) => score is null ? null : new ScorePart(score.Value, score.Version);
    }

    public sealed record ProblemPart(string Code, string Message);

    public sealed record ChangesPart(int New, int Reopened, int Fixed);

    public sealed record IssuePart(long Id, string RuleId, string Impact, string Help, ScanChangeKind Change, int Pages, string? Link);
}

/// <summary>An event to send: its name and body.</summary>
public sealed record WebhookEvent(string Type, WebhookEvents.Body Body)
{
    /// <summary>The JSON sent for delivery <paramref name="deliveryId"/>: <c>id</c> first, then the body's fields.</summary>
    public string Serialize(Guid deliveryId)
    {
        var body = JsonSerializer.SerializeToNode(Body, WebhookEvents.Json)!.AsObject();
        var json = new System.Text.Json.Nodes.JsonObject { ["id"] = deliveryId.ToString() };
        foreach (var (key, value) in body.ToList())
        {
            body.Remove(key);
            json[key] = value;
        }

        return json.ToJsonString(WebhookEvents.Json);
    }
}
