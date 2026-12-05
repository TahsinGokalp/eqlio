using Eqlio.Core.Scoring;

namespace Eqlio.Core.Retention;

/// <summary>
/// What is kept of a scan whose results were removed under a retention rule: the counts the scan lists show and the
/// score the trend charts are drawn from, as they were when the results were removed.
/// </summary>
/// <param name="PageCount">Pages the scan visited or meant to visit (pages left out by robots.txt are not counted).</param>
/// <param name="PagesDone">Of those, the pages that were visited.</param>
/// <param name="IssueCount">Elements that failed a rule.</param>
/// <param name="NeedsReviewCount">Elements the engine could not decide on.</param>
/// <param name="Score">The score and the counted issues by severity.</param>
public record ScanArchive(int PageCount, int PagesDone, int IssueCount, int NeedsReviewCount, ScanScore Score);
