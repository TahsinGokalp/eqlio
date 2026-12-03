namespace Eqlio.Core.Issues;

/// <summary>
/// A person's decision on an issue the rule engine could not decide on (<see cref="Scans.ScanIssueKind.NeedsReview"/>).
/// No decision yet is <c>null</c>.
/// </summary>
public enum IssueReview
{
    /// <summary>It is a barrier: the issue counts as a failure from now on, in every scan that found it.</summary>
    Problem,

    /// <summary>It is not a barrier. The issue stays in the review list with this decision and never counts.</summary>
    NotProblem,

    /// <summary>Put aside to decide later. The issue stays in the review list and does not count.</summary>
    Later,
}
