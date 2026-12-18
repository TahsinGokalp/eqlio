using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Audits;

/// <summary>What the rule engine found for each success criterion in the scan an audit is compared with.</summary>
public sealed class AutomatedFindings
{
    private readonly Dictionary<string, Counts> _byCriterion = new(StringComparer.Ordinal);

    public static readonly AutomatedFindings None = new(null, null);

    private AutomatedFindings(Guid? scanId, DateTimeOffset? scanDate)
    {
        ScanId = scanId;
        ScanDate = scanDate;
    }

    /// <summary>The scan the findings come from; empty when the project has none.</summary>
    public Guid? ScanId { get; }

    public DateTimeOffset? ScanDate { get; }

    public Counts For(string criterion) => _byCriterion.GetValueOrDefault(criterion) ?? Counts.Empty;

    /// <summary>
    /// The findings of the scan the sample was drawn from, or, without one, of the project's latest finished scan of
    /// the whole site (of one page when there is none). Ignored issues and false positives are left out.
    /// </summary>
    public static async Task<AutomatedFindings> LoadAsync(EqlioDbContext db, Audit audit, CancellationToken cancellationToken)
    {
        var finished = db.Scans.AsNoTracking()
            .Where(s => s.ProjectId == audit.ProjectId && s.Status != ScanStatus.Pending && s.Status != ScanStatus.Running);
        var scan = audit.SampleScanId is { } sampleScan
            ? await finished.Where(s => s.Id == sampleScan).Select(s => new { s.Id, s.CreatedAt }).FirstOrDefaultAsync(cancellationToken)
            : null;
        scan ??= await finished
            .Where(s => s.Mode != ScanMode.Flow && s.PrunedAt == null && db.ScanPages.Any(p => p.ScanId == s.Id && p.Status == ScanPageStatus.Completed))
            .OrderByDescending(s => s.Mode == ScanMode.Site)
            .ThenByDescending(s => s.CreatedAt)
            .Select(s => new { s.Id, s.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return None;
        }

        var occurrences = await db.ScanIssues.AsNoTracking()
            .Where(o => o.ScanId == scan.Id && o.IssueId != null)
            .Where(o => o.Issue!.Status == IssueStatus.Open || o.Issue.Status == IssueStatus.Fixed)
            .Where(o => o.Issue!.Review == null || o.Issue.Review != IssueReview.NotProblem)
            .Select(o => new
            {
                IssueId = o.IssueId!.Value,
                Violation = o.Kind == ScanIssueKind.Violation || o.Issue!.Review == IssueReview.Problem,
                Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                Tags = o.EngineRule == null ? o.Tags : o.EngineRule.Tags,
                o.RuleId,
                o.Help,
                PageUrl = db.ScanPages.Where(p => p.Id == o.PageId).Select(p => p.FinalUrl ?? p.Url).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var findings = new AutomatedFindings(scan.Id, scan.CreatedAt);
        foreach (var o in occurrences)
        {
            var numbers = o.Criteria ?? [.. o.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
            // RGAA criteria are counted under their key (RGAA-1.1), from the rule's tags naming their tests.
            foreach (var number in numbers.Concat(Audits.France.Rgaa.FromEngineTags(o.Tags).Select(c => c.Key)))
            {
                if (!findings._byCriterion.TryGetValue(number, out var counts))
                {
                    findings._byCriterion[number] = counts = new Counts();
                }

                counts.Add(o.IssueId, o.Violation, o.RuleId, o.Help, o.PageUrl is null ? null : PageAddress.Key(o.PageUrl));
            }
        }

        return findings;
    }

    /// <summary>The issues found for one criterion, in all and page by page (by <see cref="PageAddress.Key"/>).</summary>
    public sealed class Counts
    {
        public static readonly Counts Empty = new();

        private readonly Dictionary<long, (string RuleId, string Help, bool Violation, HashSet<string> Pages)> _issues = [];
        private readonly HashSet<long> _violations = [];
        private readonly HashSet<long> _toReview = [];
        private readonly Dictionary<string, (HashSet<long> Violations, HashSet<long> ToReview)> _byPage = new(StringComparer.Ordinal);

        public int Violations => _violations.Count;

        public int NeedsReview => _toReview.Except(_violations).Count();

        /// <summary>The issues, failures first, then by the number of pages.</summary>
        public IEnumerable<AutomatedIssueDto> Issues => _issues
            .Select(i => new AutomatedIssueDto(i.Key, i.Value.RuleId, i.Value.Help, i.Value.Violation, i.Value.Pages.Count))
            .OrderByDescending(i => i.Violation)
            .ThenByDescending(i => i.PageCount)
            .ThenBy(i => i.RuleId, StringComparer.Ordinal)
            .ThenBy(i => i.Id);

        /// <summary>The issues found on one page, failures first.</summary>
        public IEnumerable<AutomatedIssueDto> IssuesOn(string url)
        {
            var key = PageAddress.Key(url);
            return Issues.Where(i => _issues[i.Id].Pages.Contains(key));
        }

        public void Add(long issueId, bool violation, string ruleId, string help, string? pageKey)
        {
            (violation ? _violations : _toReview).Add(issueId);
            if (!_issues.TryGetValue(issueId, out var issue))
            {
                issue = (ruleId, help, false, new HashSet<string>(StringComparer.Ordinal));
            }

            _issues[issueId] = issue with { Violation = issue.Violation || violation };
            if (pageKey is not null)
            {
                issue.Pages.Add(pageKey);
            }

            if (pageKey is not null)
            {
                if (!_byPage.TryGetValue(pageKey, out var page))
                {
                    _byPage[pageKey] = page = ([], []);
                }

                (violation ? page.Violations : page.ToReview).Add(issueId);
            }
        }

        public AutomatedCountDto OnPage(string url) =>
            _byPage.TryGetValue(PageAddress.Key(url), out var page)
                ? new AutomatedCountDto(page.Violations.Count, page.ToReview.Except(page.Violations).Count())
                : new AutomatedCountDto(0, 0);
    }
}

/// <summary>The results of one audit, read once and looked up per criterion.</summary>
public sealed class AuditResults
{
    private readonly Dictionary<(string Criterion, string? Page), AuditResult> _results;

    private AuditResults(List<AuditResult> results, IReadOnlyList<string> pages)
    {
        _results = results.ToDictionary(r => (r.Criterion, r.PageUrl));
        Pages = pages;
    }

    /// <summary>The addresses of the sample's pages, in order.</summary>
    public IReadOnlyList<string> Pages { get; }

    public static async Task<AuditResults> LoadAsync(EqlioDbContext db, Guid auditId, string? criterion, CancellationToken cancellationToken)
    {
        var results = await db.AuditResults.AsNoTracking()
            .Where(r => r.AuditId == auditId && (criterion == null || r.Criterion == criterion))
            .ToListAsync(cancellationToken);
        var pages = await db.AuditSamplePages.AsNoTracking()
            .Where(p => p.AuditId == auditId)
            .OrderBy(p => p.Position)
            .Select(p => p.Url)
            .ToListAsync(cancellationToken);
        return new AuditResults(results, pages);
    }

    public AuditResult? Own(string criterion) => _results.GetValueOrDefault((criterion, null));

    public AuditResult? OnPage(string criterion, string url) => _results.GetValueOrDefault((criterion, url));

    /// <summary>The criterion's overall result, from its own result and those of the pages now in the sample.</summary>
    public AuditOutcome Overall(string criterion) =>
        AuditOutcomes.Overall(
            Own(criterion)?.Outcome ?? AuditOutcome.NotChecked,
            [.. Pages.Select(url => OnPage(criterion, url)?.Outcome ?? AuditOutcome.NotChecked)]);

    /// <summary>The latest change to any result of the criterion.</summary>
    public AuditResult? Latest(string criterion) =>
        _results.Values.Where(r => r.Criterion == criterion && (r.PageUrl is null || Pages.Contains(r.PageUrl)))
            .MaxBy(r => r.UpdatedAt);
}

/// <param name="Violations">Issues the engine found failing.</param>
/// <param name="NeedsReview">Issues the engine could not decide on and no one has decided yet.</param>
public record AutomatedCountDto(int Violations, int NeedsReview);

/// <param name="Violation">Whether it failed somewhere; otherwise the engine could not decide on it.</param>
/// <param name="PageCount">Pages of the scan it was found on.</param>
public record AutomatedIssueDto(long Id, string RuleId, string Help, bool Violation, int PageCount);
