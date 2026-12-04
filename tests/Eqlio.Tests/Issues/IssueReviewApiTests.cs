using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>Deciding on results the rule engine could not decide on.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueReviewApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Undecided_results_are_listed_apart_from_failures_and_are_not_counted()
    {
        var (scanId, projectId, ids) = await StoreAsync(
            (ScanIssueKind.Violation, "logo"), (ScanIssueKind.NeedsReview, "hero"), (ScanIssueKind.NeedsReview, "banner"));

        var violations = await ListAsync($"/api/projects/{projectId}/issues?kind=violation");
        Assert.Equal([ids[0]], violations.Items.Select(i => i.Id));
        var review = await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview");
        Assert.Equal(2, review.Total);
        Assert.All(review.Items, item => Assert.Null(item.Review));

        var scan = await ScanAsync(scanId);
        Assert.Equal((1, 2), (scan.IssueCount, scan.NeedsReviewCount));
    }

    [Fact]
    public async Task A_result_decided_to_be_a_problem_becomes_a_failure_and_can_be_taken_back()
    {
        var (scanId, projectId, ids) = await StoreAsync(
            (ScanIssueKind.Violation, "logo"), (ScanIssueKind.NeedsReview, "hero"), (ScanIssueKind.NeedsReview, "banner"));

        var response = await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[1]}", new { review = "problem" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var state = await response.Content.ReadFromJsonAsync<State>();
        Assert.Equal("problem", state!.Review);
        var change = Assert.Single(state.History);
        Assert.Equal((true, "problem", "open", "open"), (change.ReviewChanged, change.Review, change.FromStatus, change.ToStatus));

        // It is in the issue list now, counted, and no longer in the review list.
        var violations = await ListAsync($"/api/projects/{projectId}/issues?kind=violation");
        Assert.Equal([ids[0], ids[1]], violations.Items.Select(i => i.Id).Order());
        Assert.Equal("problem", violations.Items.Single(i => i.Id == ids[1]).Review);
        Assert.Equal([ids[2]], (await ListAsync($"/api/scans/{scanId}/issue-groups?kind=needsReview")).Items.Select(i => i.Id));
        var scan = await ScanAsync(scanId);
        Assert.Equal((2, 1), (scan.IssueCount, scan.NeedsReviewCount));
        Assert.Equal("violation", (await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids[1]}"))!.Kind);

        // Taking the decision back makes it a result to review again.
        response = await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[1]}", new { review = "pending" });
        state = await response.Content.ReadFromJsonAsync<State>();
        Assert.Null(state!.Review);
        Assert.Equal(2, state.History.Count);
        Assert.Equal(2, (await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview")).Total);
        Assert.Equal((1, 2), ((await ScanAsync(scanId)).IssueCount, (await ScanAsync(scanId)).NeedsReviewCount));
    }

    [Fact]
    public async Task Not_a_problem_and_later_stay_in_the_review_list_and_filter_by_decision()
    {
        var (scanId, projectId, ids) = await StoreAsync(
            (ScanIssueKind.NeedsReview, "hero"), (ScanIssueKind.NeedsReview, "banner"), (ScanIssueKind.NeedsReview, "card"));

        var response = await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0] }, review = "notProblem" });
        Assert.Equal(1, (await response.Content.ReadFromJsonAsync<BulkResult>())!.Changed);
        response = await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0], ids[1] }, review = "later" });
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<BulkResult>())!.Changed);
        response = await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0], ids[1] }, review = "later" });
        Assert.Equal(0, (await response.Content.ReadFromJsonAsync<BulkResult>())!.Changed);

        var all = await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview");
        Assert.Equal(3, all.Total);
        Assert.Equal([ids[2]], (await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview&review=pending")).Items.Select(i => i.Id));
        Assert.Equal(3, (await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview&review=pending,later")).Total);
        Assert.Empty((await ListAsync($"/api/projects/{projectId}/issues?kind=needsReview&review=notProblem")).Items);

        var scan = await ScanAsync(scanId);
        Assert.Equal((0, 3), (scan.IssueCount, scan.NeedsReviewCount));
    }

    [Fact]
    public async Task Wrong_decisions_are_refused()
    {
        var (scanId, _, ids) = await StoreAsync((ScanIssueKind.Violation, "logo"), (ScanIssueKind.NeedsReview, "hero"));

        await AssertProblemAsync(await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[1]}", new { review = "maybe" }), "review");
        await AssertProblemAsync(await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[0]}", new { review = "problem" }), "review");
        await AssertProblemAsync(await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0], ids[1] }, review = "later" }), "review");
        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups?review=maybe"), "review");

        Assert.Null((await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids[1]}"))!.State.Review);
    }

    private async Task<GroupList> ListAsync(string url) => (await admin.Http.GetFromJsonAsync<GroupList>(url))!;

    private async Task<ScanCounts> ScanAsync(Guid scanId) =>
        (await admin.Http.GetFromJsonAsync<ScanDetail>($"/api/scans/{scanId}"))!.Summary;

    private static async Task AssertProblemAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), $"No error for {field}");
    }

    /// <summary>A project with one scan of one page that found these results.</summary>
    private async Task<(Guid ScanId, Guid ProjectId, List<long> Ids)> StoreAsync(params (ScanIssueKind Kind, string Element)[] findings)
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var page = new ScanPage { ScanId = scanId, Url = "https://example.com/", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();

        var ids = new List<long>();
        foreach (var (kind, element) in findings)
        {
            var fingerprint = IssueFingerprint.Compute("color-contrast", element, null);
            var issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                Kind = kind,
                RuleId = "color-contrast",
                FirstSeenAt = DateTimeOffset.UtcNow,
                LastSeenAt = DateTimeOffset.UtcNow,
                LastScanId = scanId,
            };
            db.Issues.Add(issue);
            await db.SaveChangesAsync();
            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scanId,
                PageId = page.Id,
                IssueId = issue.Id,
                Kind = kind,
                RuleId = "color-contrast",
                Impact = "serious",
                Help = "Elements must meet minimum color contrast ratio thresholds",
                Tags = ["wcag2aa", "wcag143"],
                Viewports = ["desktop"],
                Selector = element,
            });
            ids.Add(issue.Id);
        }

        await db.SaveChangesAsync();
        return (scanId, projectId, ids);
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Change(string FromStatus, string ToStatus, bool ReviewChanged, string? Review);

    private sealed record State(string Status, string? Review, List<Change> History);

    private sealed record Detail(string Kind, State State);

    private sealed record Group(long Id, string Kind, string? Review);

    private sealed record GroupList(List<Group> Items, int Total);

    private sealed record BulkResult(int Changed);

    private sealed record ScanCounts(int IssueCount, int NeedsReviewCount);

    private sealed record ScanDetail(ScanCounts Summary);
}
