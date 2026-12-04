using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Flows;

/// <summary>What a flow is for.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<UserFlowKind>))]
public enum UserFlowKind
{
    /// <summary>
    /// Signs in by filling in the site's form. Runs once at the start of each scan of the project; the session it
    /// leaves (cookies and storage) is used for every page the scan checks. A project has at most one.
    /// </summary>
    SignIn,

    /// <summary>
    /// Goes through steps a visitor takes (a form, a cart, a dialog) and checks the page at each <c>scan</c> step as a
    /// page state of its own. Run on request as a scan of its own.
    /// </summary>
    Journey,
}

/// <summary>
/// A scripted user flow of a project: a declarative list of steps (<see cref="FlowStep"/>). No script of the user is
/// ever run; each step is one of a fixed set of actions.
/// </summary>
public class UserFlow
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public required string Name { get; set; }

    public UserFlowKind Kind { get; set; }

    public List<FlowStep> Steps { get; set; } = [];

    /// <summary>The names of the flow's secret values (such as a password), without the values.</summary>
    public List<string> SecretNames { get; set; } = [];

    /// <summary>The secret values as a JSON object of name and value, encrypted; null without secrets.</summary>
    public string? SecretsCipher { get; set; }

    /// <summary>
    /// The only origin secrets are typed into: the project's home address when they were saved. A step that would
    /// type one into a page of another origin fails instead.
    /// </summary>
    public string? SecretsOrigin { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>The actions a step can take.</summary>
public static class FlowAction
{
    /// <summary>Opens an address: absolute, or a path on the project's site.</summary>
    public const string Goto = "goto";

    /// <summary>Clicks an element.</summary>
    public const string Click = "click";

    /// <summary>Types into a field: a text, or a secret by name.</summary>
    public const string Fill = "fill";

    /// <summary>Chooses an option of a list box, by its label or value.</summary>
    public const string Select = "select";

    /// <summary>Waits until an element is visible, or for a number of milliseconds.</summary>
    public const string Wait = "wait";

    /// <summary>Checks the page as it is now, as a page state of its own.</summary>
    public const string Scan = "scan";

    /// <summary>
    /// Not a step anyone writes: after a sign-in flow is tried, the project's home address is opened to see whether
    /// the site took the session.
    /// </summary>
    public const string Verify = "verify";

    public static readonly IReadOnlyList<string> All = [Goto, Click, Fill, Select, Wait, Scan];
}

/// <summary>One step of a flow. Which fields count depends on <see cref="Action"/>.</summary>
/// <param name="Action">One of <see cref="FlowAction.All"/>.</param>
/// <param name="Target">The element of <c>click</c>, <c>fill</c>, <c>select</c> and (optionally) <c>wait</c>.</param>
/// <param name="Url">The address of <c>goto</c>.</param>
/// <param name="Text">The text <c>fill</c> types, shown and stored as it is.</param>
/// <param name="Secret">The name of the secret <c>fill</c> types instead of a text.</param>
/// <param name="Option">The option <c>select</c> chooses, by its label or value.</param>
/// <param name="Milliseconds">How long <c>wait</c> waits without a target.</param>
/// <param name="State">The name of the page state a <c>scan</c> step records, such as "cart — error shown".</param>
public sealed record FlowStep(
    string Action,
    FlowTarget? Target = null,
    string? Url = null,
    string? Text = null,
    string? Secret = null,
    string? Option = null,
    int? Milliseconds = null,
    string? State = null)
{
    /// <summary>A short English description for logs and step results, without any typed text or secret.</summary>
    public string Describe() => Action switch
    {
        FlowAction.Goto => Url ?? string.Empty,
        FlowAction.Scan => State ?? string.Empty,
        FlowAction.Wait when Target is null => $"{Milliseconds} ms",
        _ => Target?.Describe() ?? string.Empty,
    };
}

/// <summary>
/// How a step finds its element: by role and accessible name, by the label of a field, or by a CSS selector. Exactly
/// one way is given; the name is optional with a role.
/// </summary>
public sealed record FlowTarget(string? Role = null, string? Name = null, string? Label = null, string? Css = null)
{
    public string Describe() =>
        Role is not null ? (Name is null ? Role : $"{Role} \"{Name}\"")
        : Label is not null ? $"label \"{Label}\""
        : $"css {Css}";
}

/// <summary>How a step went.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FlowStepStatus>))]
public enum FlowStepStatus
{
    Passed,
    Failed,

    /// <summary>A step before it failed, so it was not run.</summary>
    NotRun,
}

/// <summary>The result of one step of a flow in a scan.</summary>
/// <param name="Flow">The flow the step belongs to: the sign-in flow runs before a journey or a site scan.</param>
/// <param name="Index">The step's place in its flow, from 0.</param>
/// <param name="Description">What the step acts on (<see cref="FlowStep.Describe"/>), never a typed value.</param>
/// <param name="Url">The page's address after the step.</param>
/// <param name="Problem">Why the step failed.</param>
/// <param name="ScreenshotPath">A screenshot of the page when the step failed, with password fields and secrets masked.</param>
public sealed record FlowStepResult(
    UserFlowKind Flow,
    int Index,
    string Action,
    string Description,
    FlowStepStatus Status,
    string? Url = null,
    int DurationMs = 0,
    ScanProblem? Problem = null,
    string? ScreenshotPath = null);

/// <summary>The secret values of a flow, by name; only kept encrypted (<see cref="UserFlow.SecretsCipher"/>).</summary>
public sealed class FlowSecrets
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Dictionary<string, string> Values { get; set; } = new(StringComparer.Ordinal);

    public string ToJson() => JsonSerializer.Serialize(Values, Json);

    public static FlowSecrets? FromJson(string json)
    {
        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, string>>(json, Json);
            return values is null ? null : new FlowSecrets { Values = new Dictionary<string, string>(values, StringComparer.Ordinal) };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
