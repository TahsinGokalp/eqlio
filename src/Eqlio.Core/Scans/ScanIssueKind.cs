namespace Eqlio.Core.Scans;

public enum ScanIssueKind
{
    /// <summary>The rule failed for the element.</summary>
    Violation,

    /// <summary>The engine could not decide whether the rule passes for the element; a person needs to look.</summary>
    NeedsReview,
}
