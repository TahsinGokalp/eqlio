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

/// <summary>Changing an issue's status and note through the API.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueStatusApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_status_and_a_note_are_changed_and_the_issue_shows_who_changed_them()
    {
        var (_, _, ids) = await StoreAsync("logo", "photo");
        var issue = ids[0];

        var detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{issue}");
        Assert.Equal("open", detail!.State.Status);
        Assert.Empty(detail.State.History);

        var response = await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { status = "falsePositive", note = "Decorative" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var state = await response.Content.ReadFromJsonAsync<State>();
        Assert.Equal(("falsePositive", "Decorative"), (state!.Status, state.Note));
        var change = Assert.Single(state.History);
        Assert.Equal(("open", "falsePositive", "manual", EqlioApp.AdminEmail, "Decorative"), (change.FromStatus, change.ToStatus, change.Cause, change.ChangedBy, change.Note));
        Assert.NotNull(state.StatusChangedAt);

        // The note alone.
        response = await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { note = "Decorative, checked with the designer" });
        state = await response.Content.ReadFromJsonAsync<State>();
        Assert.Equal("falsePositive", state!.Status);
        Assert.Equal(2, state.History.Count);
        Assert.True(state.History[0].NoteChanged);

        detail = await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{issue}");
        Assert.Equal("Decorative, checked with the designer", detail!.State.Note);
        Assert.Equal(2, detail.State.History.Count);

        // The lists show the status and filter by it.
        var projectList = await admin.Http.GetFromJsonAsync<GroupList>($"/api/projects/{detail.ProjectId}/issues?status=falsePositive");
        Assert.Equal("falsePositive", Assert.Single(projectList!.Items).Status);
        projectList = await admin.Http.GetFromJsonAsync<GroupList>($"/api/projects/{detail.ProjectId}/issues?status=open,ignored");
        Assert.Equal([ids[1]], projectList!.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Several_issues_change_at_once()
    {
        var (scanId, _, ids) = await StoreAsync("logo", "photo", "badge");

        var response = await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0], ids[1] }, status = "ignored", note = "Third-party widget" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<BulkResult>())!.Changed);

        // Already ignored ones are left alone.
        response = await admin.PostAsync("/api/issues/status", new { ids = new[] { ids[0], ids[1], ids[2] }, status = "ignored" });
        Assert.Equal(1, (await response.Content.ReadFromJsonAsync<BulkResult>())!.Changed);

        var list = await admin.Http.GetFromJsonAsync<GroupList>($"/api/scans/{scanId}/issue-groups?status=ignored");
        Assert.Equal(3, list!.Total);
        Assert.Equal("Third-party widget", (await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids[0]}"))!.State.Note);
    }

    [Fact]
    public async Task Wrong_changes_are_refused()
    {
        var (_, _, ids) = await StoreAsync("logo");
        var issue = ids[0];

        await AssertProblemAsync(await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { status = "closed" }), "status");
        await AssertProblemAsync(await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { }), "status");
        await AssertProblemAsync(await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { note = new string('x', Issue.NoteMaxLength + 1) }), "note");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.SendAsync(HttpMethod.Patch, "/api/issues/999999", new { status = "fixed" })).StatusCode);

        await AssertProblemAsync(await admin.PostAsync("/api/issues/status", new { ids = Array.Empty<long>(), status = "fixed" }), "ids");
        await AssertProblemAsync(await admin.PostAsync("/api/issues/status", new { ids = new[] { issue } }), "status");
        await AssertProblemAsync(await admin.PostAsync("/api/issues/status", new { ids = new[] { issue, 999999L }, status = "fixed" }), "ids");
        await AssertProblemAsync(await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/issue-groups?status=closed"), "status");

        // A change needs a signed-in user and the request token.
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { status = "fixed" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { status = "fixed" }, withToken: false)).StatusCode);

        Assert.Equal("open", (await admin.Http.GetFromJsonAsync<Detail>($"/api/issues/{issue}"))!.State.Status);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), $"No error for {field}");
    }

    /// <summary>A project with one scan of one page that found these elements' issues.</summary>
    private async Task<(Guid ScanId, Guid ProjectId, List<long> Ids)> StoreAsync(params string[] elements)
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
        foreach (var element in elements)
        {
            var fingerprint = IssueFingerprint.Compute(ScanIssueKind.Violation, "image-alt", element, null);
            var issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                RuleId = "image-alt",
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
                RuleId = "image-alt",
                Impact = "critical",
                Help = "Images must have alternative text",
                Tags = ["wcag2a", "wcag111"],
                Viewports = ["desktop"],
                Selector = element,
            });
            ids.Add(issue.Id);
        }

        await db.SaveChangesAsync();
        return (scanId, projectId, ids);
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Change(string FromStatus, string ToStatus, bool NoteChanged, string? Note, string Cause, string? ChangedBy, Guid? ScanId);

    private sealed record State(string Status, string? Note, DateTimeOffset? StatusChangedAt, DateTimeOffset? ReopenedAt, List<Change> History);

    private sealed record Detail(Guid ProjectId, State State);

    private sealed record Group(long Id, string Status);

    private sealed record GroupList(List<Group> Items, int Total);

    private sealed record BulkResult(int Changed);
}
