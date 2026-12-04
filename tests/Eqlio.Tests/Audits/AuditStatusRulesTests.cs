using Eqlio.Core.Audits;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>How a criterion's status follows from a person's results, and how the statuses add up.</summary>
public sealed class AuditStatusRulesTests
{
    [Theory]
    [InlineData(AuditOutcome.NotChecked, CriterionStatus.NotEvaluated)]
    [InlineData(AuditOutcome.Pass, CriterionStatus.Passed)]
    [InlineData(AuditOutcome.Fail, CriterionStatus.Failed)]
    [InlineData(AuditOutcome.NotApplicable, CriterionStatus.NotApplicable)]
    public void The_status_comes_from_the_manual_result(AuditOutcome manual, CriterionStatus status) =>
        Assert.Equal(status, AuditStatusRules.Status(manual));

    [Fact]
    public void A_criterion_the_scan_found_clean_is_not_evaluated_without_a_manual_result()
    {
        // The scan found nothing and a page is still open: not passed.
        Assert.Equal(AutomatedStatus.Clean, AuditStatusRules.Automated(WcagAutomation.Automated, violations: 0, hasScan: true));
        var overall = AuditOutcomes.Overall(AuditOutcome.NotChecked, [AuditOutcome.Pass, AuditOutcome.NotChecked]);
        Assert.Equal(CriterionStatus.NotEvaluated, AuditStatusRules.Status(overall));
        Assert.Equal(CriterionStatus.NotEvaluated, AuditStatusRules.Status(AuditOutcomes.Overall(AuditOutcome.NotChecked, [])));
    }

    [Fact]
    public void The_automated_result_tells_failures_clean_not_covered_and_no_scan_apart()
    {
        Assert.Equal(AutomatedStatus.Violations, AuditStatusRules.Automated(WcagAutomation.Partial, 3, hasScan: true));
        Assert.Equal(AutomatedStatus.Clean, AuditStatusRules.Automated(WcagAutomation.Automated, 0, hasScan: true));
        Assert.Equal(AutomatedStatus.NotCovered, AuditStatusRules.Automated(WcagAutomation.Manual, 0, hasScan: true));
        Assert.Equal(AutomatedStatus.NoScan, AuditStatusRules.Automated(WcagAutomation.Automated, 0, hasScan: false));
    }

    [Fact]
    public void The_share_of_criteria_met_is_given_only_once_every_criterion_is_evaluated()
    {
        var open = AuditStatusRules.Summarize(
            [CriterionStatus.Passed, CriterionStatus.Passed, CriterionStatus.NotApplicable, CriterionStatus.NotEvaluated]);
        Assert.Equal(new AuditTableSummary(4, 2, 0, 1, 1, null), open);

        var done = AuditStatusRules.Summarize(
            [CriterionStatus.Passed, CriterionStatus.Failed, CriterionStatus.NotApplicable]);
        Assert.Equal(new AuditTableSummary(3, 1, 1, 1, 0, 66), done);

        Assert.Null(AuditStatusRules.Summarize([]).MetPercent);
    }
}
