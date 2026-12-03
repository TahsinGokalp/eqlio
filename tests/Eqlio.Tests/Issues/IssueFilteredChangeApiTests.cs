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

/// <summary>Changing every issue the list's filters match, on every page of the list.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueFilteredChangeApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task Every_matching_issue_changes_beyond_the_first_page_and_the_others_are_left_alone()
    {
        var findings = Enumerable.Range(0, 7).Select(i => (ScanIssueKind.Violation, $"serious-{i}", "serious"))
            .Concat(Enumerable.Range(0, 3).Select(i => (ScanIssueKind.Violation, $"minor-{i}", "minor")))
            .ToArray();
        var (scanId, projectId, ids) = await StoreAsync(findings);

        // The list shows the first page only; the change covers all seven.
        var page = await ListAsync($"/api/projects/{projectId}/issues?kind=violation&impact=serious&pageSize=2");
        Assert.Equal((2, 7), (page.Items.Count, page.Total));

        var response = await admin.PostAsync(
            $"/api/projects/{projectId}/issues/status?kind=violation&impact=serious&page=2&pageSize=2&sort=rule",
            new { status = "ignored", note = "Third-party widget", expected = 7 });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new Result(7, 7), await response.Content.ReadFromJsonAsync<Result>());

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var issues = await db.Issues.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id);
        Assert.All(ids.Take(7), id => Assert.Equal((IssueStatus.Ignored, "Third-party widget"), (issues[id].Status, issues[id].Note)));
        Assert.All(ids.Skip(7), id => Assert.Equal((IssueStatus.Open, (string?)null), (issues[id].Status, issues[id].Note)));
        Assert.Equal(7, await db.IssueStatusChanges.CountAsync(c => ids.Contains(c.IssueId) && c.Cause == IssueStatusCause.Manual));

        // The same change again matches the same issues and changes none; the scan's list takes it too.
        response = await admin.PostAsync($"/api/scans/{scanId}/issue-groups/status?impact=serious", new { status = "ignored" });
        Assert.Equal(new Result(7, 0), await response.Content.ReadFromJsonAsync<Result>());
        response = await admin.PostAsync($"/api/scans/{scanId}/issue-groups/status?status=open", new { status = "fixed" });
        Assert.Equal(new Result(3, 3), await response.Content.ReadFromJsonAsync<Result>());
    }

    [Fact]
    public async Task A_different_number_than_agreed_changes_nothing()
    {
        var (_, projectId, ids) = await StoreAsync(
            (ScanIssueKind.Violation, "logo", "serious"), (ScanIssueKind.Violation, "hero", "serious"));

        var response = await admin.PostAsync($"/api/projects/{projectId}/issues/status", new { status = "fixed", expected = 1 });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, problem.RootElement.GetProperty("matched").GetInt32());

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.False(await db.Issues.AnyAsync(i => ids.Contains(i.Id) && i.Status != IssueStatus.Open));
    }

    [Fact]
    public async Task Review_decisions_go_to_every_matching_result_to_review()
    {
        var (scanId, projectId, _) = await StoreAsync(
            (ScanIssueKind.Violation, "logo", "serious"), (ScanIssueKind.NeedsReview, "hero", "serious"),
            (ScanIssueKind.NeedsReview, "banner", "minor"));

        var response = await admin.PostAsync(
            $"/api/projects/{projectId}/issues/status?kind=needsReview&review=pending", new { review = "problem", expected = 2 });
        Assert.Equal(new Result(2, 2), await response.Content.ReadFromJsonAsync<Result>());

        // Both are failures now, and the review list is empty.
        Assert.Equal(3, (await ListAsync($"/api/scans/{scanId}/issue-groups?kind=violation")).Total);
        Assert.Equal(0, (await ListAsync($"/api/scans/{scanId}/issue-groups?kind=needsReview")).Total);

        // A decision for a list that holds failures is refused.
        await AssertProblemAsync(await admin.PostAsync($"/api/projects/{projectId}/issues/status", new { review = "later" }), "review");
    }

    [Fact]
    public async Task Wrong_changes_are_refused()
    {
        var (scanId, projectId, _) = await StoreAsync((ScanIssueKind.Violation, "logo", "serious"));

        await AssertProblemAsync(await admin.PostAsync($"/api/projects/{projectId}/issues/status", new { }), "status");
        await AssertProblemAsync(await admin.PostAsync($"/api/projects/{projectId}/issues/status", new { status = "gone" }), "status");
        await AssertProblemAsync(await admin.PostAsync($"/api/projects/{projectId}/issues/status?impact=huge", new { status = "fixed" }), "impact");
        await AssertProblemAsync(await admin.PostAsync($"/api/scans/{scanId}/issue-groups/status", new { status = "fixed", expected = -1 }), "expected");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.PostAsync($"/api/projects/{Guid.NewGuid()}/issues/status", new { status = "fixed" })).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.PostAsync($"/api/scans/{Guid.NewGuid()}/issue-groups/status", new { status = "fixed" })).StatusCode);
    }

    private async Task<GroupList> ListAsync(string url) => (await admin.Http.GetFromJsonAsync<GroupList>(url))!;

    private static async Task AssertProblemAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), $"No error for {field}");
    }

    /// <summary>A project with one scan of one page that found these results.</summary>
    private async Task<(Guid ScanId, Guid ProjectId, List<long> Ids)> StoreAsync(
        params (ScanIssueKind Kind, string Element, string Impact)[] findings)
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
        foreach (var (kind, element, impact) in findings)
        {
            var fingerprint = IssueFingerprint.Compute(kind, "color-contrast", element, null);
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
                Impact = impact,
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

    private sealed record Result(int Matched, int Changed);

    private sealed record Group(long Id);

    private sealed record GroupList(List<Group> Items, int Total);
}
