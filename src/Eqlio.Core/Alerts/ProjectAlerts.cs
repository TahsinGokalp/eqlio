namespace Eqlio.Core.Alerts;

/// <summary>
/// When a project's people are told about a scan by e-mail. Stored with the project as JSON; a project without
/// recipients sends no e-mail. Webhooks are set up apart from this (<see cref="Webhook"/>).
/// </summary>
public class ProjectAlerts
{
    public const int MaxRecipients = 20;
    public const int MaxScoreDrop = 100;

    /// <summary>The addresses alerts go to.</summary>
    public List<string> Recipients { get; set; } = [];

    /// <summary>
    /// The least severity of a new issue that sends an alert: <c>critical</c>, <c>serious</c>, or null for none.
    /// </summary>
    public string? NewIssues { get; set; } = AlertRules.Critical;

    /// <summary>Whether a scan that failed or was interrupted sends an alert.</summary>
    public bool ScanFailed { get; set; } = true;

    /// <summary>
    /// The points the score must fall by, against the scan compared with, to send an alert; null for never.
    /// </summary>
    public int? ScoreDrop { get; set; }

    public ProjectAlerts Copy() => new()
    {
        Recipients = [.. Recipients],
        NewIssues = NewIssues,
        ScanFailed = ScanFailed,
        ScoreDrop = ScoreDrop,
    };
}

public static class AlertRules
{
    public const string Critical = "critical";
    public const string Serious = "serious";

    public static readonly IReadOnlyList<string> Severities = [Critical, Serious];

    /// <summary>Whether an issue of <paramref name="impact"/> is severe enough for <paramref name="least"/>.</summary>
    public static bool IsAtLeast(string? impact, string least) => least switch
    {
        Critical => impact == Critical,
        Serious => impact is Critical or Serious,
        _ => false,
    };
}
