namespace Eqlio.Core.Issues;

/// <summary>Where an issue stands.</summary>
public enum IssueStatus
{
    /// <summary>Found and not fixed yet.</summary>
    Open,

    /// <summary>Fixed: marked so by a person, or no longer found where a later scan checked.</summary>
    Fixed,

    /// <summary>Known and accepted for now. Kept by later scans and left out of the score.</summary>
    Ignored,

    /// <summary>Not a real barrier: the rule engine was wrong. Kept by later scans and left out of the score.</summary>
    FalsePositive,
}

public static class IssueStatusExtensions
{
    /// <summary>Whether an issue with this status counts toward a project's results and score.</summary>
    public static bool Counts(this IssueStatus status) => status is IssueStatus.Open or IssueStatus.Fixed;
}
