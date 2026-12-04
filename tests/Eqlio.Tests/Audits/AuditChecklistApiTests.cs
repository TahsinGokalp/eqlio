using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>An audit's checklist through the API: results, evidence, issues recorded by hand and locking.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AuditChecklistApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
        0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
        0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
        0x42, 0x60, 0x82,
    ];

    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Every_criterion_of_WCAG_22_AA_is_listed_and_takes_a_result_note_and_history()
    {
        var (project, audit) = await AuditAsync();
        var checklist = await ChecklistAsync(project, audit);
        var expected = WcagCatalog.For("2.2", "AA").Select(c => c.Number).ToList();
        Assert.Equal(expected, checklist.Criteria.Select(c => c.Number).ToList());
        Assert.Equal(55, checklist.Total);
        Assert.Equal(0, checklist.Checked);
        Assert.DoesNotContain(checklist.Criteria, c => c.Number == "4.1.1");
        Assert.All(checklist.Criteria, c => Assert.Equal("notChecked", c.Outcome));

        foreach (var number in expected)
        {
            var set = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{number}/result",
                new { outcome = "notApplicable", note = $"Checked {number}" });
            Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        }

        var result = await CriterionAsync(project, audit, "1.2.1");
        Assert.Equal("notApplicable", result.Outcome);
        Assert.Equal("Checked 1.2.1", result.Own.Note);
        Assert.Equal(App.AdminEmail, result.Own.UpdatedBy);
        Assert.Equal(App.AdminEmail, Assert.Single(result.History).User);

        await SetAsync(project, audit, "1.2.1", null, "pass", "Captions are there");
        result = await CriterionAsync(project, audit, "1.2.1");
        Assert.Equal("pass", result.Outcome);
        Assert.Equal(2, result.History.Count);
        Assert.Equal("pass", result.History[0].Outcome);
        Assert.True(result.History[0].NoteChanged);

        checklist = await ChecklistAsync(project, audit);
        Assert.Equal(checklist.Total, checklist.Checked);

        var unknown = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.6/result", new { outcome = "pass" });
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        var invalid = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.3/result",
            new { outcome = "maybe", pageUrl = "https://example.com/elsewhere" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task A_page_that_fails_fails_the_criterion_and_page_results_add_up()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, "https://example.com/", "https://example.com/contact");

        await SetAsync(project, audit, "2.1.1", "https://example.com/", "pass", null);
        var result = await CriterionAsync(project, audit, "2.1.1");
        Assert.Equal("notChecked", result.Outcome);
        Assert.Equal("pass", result.Pages[0].Result.Outcome);

        await SetAsync(project, audit, "2.1.1", "https://example.com/contact", "fail", "The menu cannot be opened with the keyboard");
        result = await CriterionAsync(project, audit, "2.1.1");
        Assert.Equal("fail", result.Outcome);

        // A pass for the whole criterion does not hide a page that failed.
        await SetAsync(project, audit, "2.1.1", null, "pass", null);
        Assert.Equal("fail", (await CriterionAsync(project, audit, "2.1.1")).Outcome);

        await SetAsync(project, audit, "2.1.1", "https://example.com/contact", "pass", null);
        Assert.Equal("pass", (await CriterionAsync(project, audit, "2.1.1")).Outcome);

        await SetAsync(project, audit, "1.2.2", "https://example.com/", "notApplicable", null);
        await SetAsync(project, audit, "1.2.2", "https://example.com/contact", "notApplicable", null);
        var item = (await ChecklistAsync(project, audit)).Criteria.Single(c => c.Number == "1.2.2");
        Assert.Equal("notApplicable", item.Outcome);
        Assert.Equal(2, item.PagesChecked);
    }

    [Fact]
    public async Task Scan_failures_are_shown_and_suggest_a_failure_until_a_person_decides()
    {
        var (project, audit) = await AuditAsync();
        await ScanWithFailureAsync(project, "wcag111");
        await SampleAsync(project, audit, "https://example.com/");

        var item = (await ChecklistAsync(project, audit)).Criteria.Single(c => c.Number == "1.1.1");
        Assert.Equal(1, item.Automated.Violations);
        Assert.Equal("fail", item.Suggested);
        Assert.Equal("notChecked", item.Outcome);

        var result = await CriterionAsync(project, audit, "1.1.1");
        Assert.Equal("image-alt", Assert.Single(result.Automated.Issues).RuleId);
        Assert.Equal(1, result.Pages[0].Automated.Violations);

        await SetAsync(project, audit, "1.1.1", null, "pass", "The image is decorative");
        item = (await ChecklistAsync(project, audit)).Criteria.Single(c => c.Number == "1.1.1");
        Assert.Equal("pass", item.Outcome);
        Assert.Null(item.Suggested);
    }

    [Fact]
    public async Task Evidence_takes_images_addresses_and_selectors_and_files_need_a_session()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, "https://example.com/");

        var uploaded = await UploadAsync(project, audit, "1.4.3", Png, "shot.png", pageUrl: "https://example.com/");
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var result = (await uploaded.Content.ReadFromJsonAsync<CriterionResult>())!;
        var screenshot = Assert.Single(result.Evidence);
        Assert.Equal("screenshot", screenshot.Kind);
        Assert.Equal("shot.png", screenshot.Value);
        Assert.Equal("image/png", screenshot.ContentType);
        Assert.Equal("https://example.com/", screenshot.PageUrl);

        var file = await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/evidence/{screenshot.Id}/file");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await file.Content.ReadAsByteArrayAsync());

        // Without a session the file is not served.
        var anonymous = app.CreateClient();
        var refused = await anonymous.GetAsync($"/api/projects/{project}/audits/{audit}/evidence/{screenshot.Id}/file");
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);

        // A file that is not an image is refused, whatever its name and type say.
        var script = await UploadAsync(project, audit, "1.4.3", "<script>alert(1)</script>"u8.ToArray(), "shot.png");
        Assert.Equal(HttpStatusCode.BadRequest, script.StatusCode);
        Assert.Contains("\"file\"", await script.Content.ReadAsStringAsync());
        var pdf = await UploadAsync(project, audit, "1.4.3", "%PDF-1.7"u8.ToArray(), "report.pdf", "application/pdf");
        Assert.Equal(HttpStatusCode.BadRequest, pdf.StatusCode);

        var url = await FormAsync(project, audit, "1.4.3", new() { ["kind"] = "url", ["value"] = "https://example.com/video" });
        Assert.Equal(HttpStatusCode.Created, url.StatusCode);
        var selector = await FormAsync(project, audit, "1.4.3", new() { ["kind"] = "selector", ["value"] = "#main > p", ["note"] = "Grey text" });
        Assert.Equal(HttpStatusCode.Created, selector.StatusCode);
        var badUrl = await FormAsync(project, audit, "1.4.3", new() { ["kind"] = "url", ["value"] = "javascript:alert(1)" });
        Assert.Equal(HttpStatusCode.BadRequest, badUrl.StatusCode);

        result = await CriterionAsync(project, audit, "1.4.3");
        Assert.Equal(["screenshot", "url", "selector"], result.Evidence.Select(e => e.Kind).ToArray());
        Assert.Equal(3, (await ChecklistAsync(project, audit)).Criteria.Single(c => c.Number == "1.4.3").EvidenceCount);

        var path = Directory.EnumerateFiles(Path.Combine(app.StoragePath, "audits"), "*", SearchOption.AllDirectories).Single();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}/evidence/{screenshot.Id}")).StatusCode);
        Assert.False(File.Exists(path));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/evidence/{screenshot.Id}/file")).StatusCode);
    }

    [Fact]
    public async Task A_failed_criterion_becomes_a_manual_issue_in_the_project_issue_list()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, "https://example.com/");
        await ScanWithFailureAsync(project, "wcag111");

        var notFailed = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.1.2/issues", new { title = "Trap" });
        Assert.Equal(HttpStatusCode.BadRequest, notFailed.StatusCode);

        await SetAsync(project, audit, "2.1.2", "https://example.com/", "fail", "Focus is trapped in the map");
        var created = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.1.2/issues",
            new { title = "Keyboard focus is trapped in the map", pageUrl = "https://example.com/", selector = "#map", impact = "critical", note = "Found with Tab" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var issue = (await created.Content.ReadFromJsonAsync<ManualIssue>())!;

        var list = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues"))!;
        Assert.Equal(2, list.Total);
        var manual = Assert.Single(list.Items, i => i.Source == "manual");
        Assert.Equal(issue.Id, manual.Id);
        Assert.Equal("Keyboard focus is trapped in the map", manual.Help);
        Assert.Equal("critical", manual.Impact);
        Assert.Equal("2.1.2", Assert.Single(manual.Criteria).Number);
        Assert.Null(manual.ScanId);
        Assert.Equal(audit, manual.AuditId);
        Assert.Equal("scan", list.Items.Single(i => i.Id != issue.Id).Source);
        Assert.Contains(list.Criteria, c => c.Number == "2.1.2");

        // Filters apply to manual issues too.
        Assert.Equal(issue.Id, Assert.Single((await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?criterion=2.1.2"))!.Items).Id);
        Assert.DoesNotContain((await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?viewport=desktop"))!.Items, i => i.Source == "manual");
        Assert.Single((await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?impact=critical"))!.Items, i => i.Id == issue.Id);
        Assert.Equal(2, (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?sort=rule"))!.Items.Count);

        var detail = (await admin.Http.GetFromJsonAsync<IssueDetail>($"/api/issues/{issue.Id}"))!;
        Assert.Equal("manual", detail.Source);
        Assert.Equal("#map", detail.Selector);
        Assert.Equal("Audit", detail.AuditName);
        Assert.Equal("Found with Tab", detail.State.Note);

        var fixedResponse = await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{issue.Id}", new { status = "fixed" });
        Assert.Equal(HttpStatusCode.OK, fixedResponse.StatusCode);

        var export = await admin.Http.GetStringAsync($"/api/projects/{project}/issues/export?format=json&status=fixed");
        using var json = JsonDocument.Parse(export);
        var exported = Assert.Single(json.RootElement.GetProperty("issues").EnumerateArray());
        Assert.Equal("manual", exported.GetProperty("source").GetString());

        Assert.Equal(issue.Id, Assert.Single((await CriterionAsync(project, audit, "2.1.2")).Issues).Id);
    }

    [Fact]
    public async Task A_locked_audit_cannot_be_changed()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, "https://example.com/");
        var uploaded = (await (await UploadAsync(project, audit, "1.4.3", Png, "shot.png")).Content.ReadFromJsonAsync<CriterionResult>())!;
        await SetAsync(project, audit, "1.4.3", null, "fail", null);

        var locked = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        var dto = (await locked.Content.ReadFromJsonAsync<LockedAudit>())!;
        Assert.Equal("completed", dto.Status);
        Assert.NotNull(dto.LockedAt);
        Assert.Equal(App.AdminEmail, dto.LockedBy);
        Assert.NotNull(dto.Sample.FrozenAt);

        var path = $"/api/projects/{project}/audits/{audit}";
        await AssertLockedAsync(await admin.PutAsync($"{path}/criteria/1.4.3/result", new { outcome = "pass" }));
        await AssertLockedAsync(await admin.PutAsync(path, new { name = "Renamed", status = "draft" }));
        await AssertLockedAsync(await admin.PutAsync($"{path}/sample", new { pages = Array.Empty<object>() }));
        await AssertLockedAsync(await admin.PostAsync($"{path}/sample/freeze", null));
        await AssertLockedAsync(await UploadAsync(project, audit, "1.4.3", Png, "other.png"));
        await AssertLockedAsync(await admin.DeleteAsync($"{path}/evidence/{uploaded.Evidence[0].Id}"));

        var criterion = await CriterionAsync(project, audit, "1.4.3");
        Assert.True(criterion.Locked);
        Assert.Equal("fail", criterion.Outcome);
        Assert.Single(criterion.Evidence);

        // Issues can still be recorded from its failures.
        var issue = await admin.PostAsync($"{path}/criteria/1.4.3/issues", new { title = "Grey on white" });
        Assert.Equal(HttpStatusCode.Created, issue.StatusCode);

        // Completing an audit through its details locks it as well.
        var (_, other) = await AuditAsync(project);
        await admin.PutAsync($"/api/projects/{project}/audits/{other}", new { name = "Other", status = "completed" });
        Assert.NotNull((await ChecklistAsync(project, other)).LockedAt);
    }

    private static async Task AssertLockedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("locked", await response.Content.ReadAsStringAsync());
    }

    private async Task<(Guid Project, Guid Audit)> AuditAsync(Guid? existing = null)
    {
        var project = existing ?? (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" })).Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", wcagVersion = "2.2", wcagLevel = "AA" });
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private async Task SampleAsync(Guid project, Guid audit, params string[] urls)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages = urls.Select(url => new { url, pageType = "other", reason = "manual" }) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task SetAsync(Guid project, Guid audit, string criterion, string? pageUrl, string outcome, string? note)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/result", new { pageUrl, outcome, note });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Checklist> ChecklistAsync(Guid project, Guid audit) =>
        (await admin.Http.GetFromJsonAsync<Checklist>($"/api/projects/{project}/audits/{audit}/checklist"))!;

    private async Task<CriterionResult> CriterionAsync(Guid project, Guid audit, string criterion) =>
        (await admin.Http.GetFromJsonAsync<CriterionResult>($"/api/projects/{project}/audits/{audit}/criteria/{criterion}"))!;

    private Task<HttpResponseMessage> UploadAsync(
        Guid project, Guid audit, string criterion, byte[] content, string name, string type = "image/png", string? pageUrl = null)
    {
        var form = new MultipartFormDataContent { { new StringContent("screenshot"), "kind" } };
        if (pageUrl is not null)
        {
            form.Add(new StringContent(pageUrl), "pageUrl");
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        form.Add(file, "file", name);
        return PostFormAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/evidence", form);
    }

    private Task<HttpResponseMessage> FormAsync(Guid project, Guid audit, string criterion, Dictionary<string, string> fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (key, value) in fields)
        {
            form.Add(new StringContent(value), key);
        }

        return PostFormAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/evidence", form);
    }

    private Task<HttpResponseMessage> PostFormAsync(string path, HttpContent content)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    /// <summary>A finished scan of the home page where one image fails a rule tagged with <paramref name="tag"/>.</summary>
    private async Task ScanWithFailureAsync(Guid project, string tag)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = ScanStatus.Completed,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now,
        };
        db.Scans.Add(scan);
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        var issue = new Issue
        {
            ProjectId = project,
            Fingerprint = Guid.NewGuid().ToString("N"),
            Signature = "image-alt img",
            RuleId = "image-alt",
            FirstSeenAt = now,
            LastSeenAt = now,
            LastScanId = scan.Id,
        };
        db.Issues.Add(issue);
        await db.SaveChangesAsync();
        db.ScanIssues.Add(new ScanIssue
        {
            ScanId = scan.Id,
            PageId = page.Id,
            IssueId = issue.Id,
            RuleId = "image-alt",
            Impact = "critical",
            Help = "Images must have alternative text",
            Tags = [tag],
            Viewports = ["desktop"],
            Selector = "img",
        });
        await db.SaveChangesAsync();
    }

    private static class App
    {
        public const string AdminEmail = EqlioApp.AdminEmail;
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Counts(int Violations, int NeedsReview);

    private sealed record Item(string Number, string Outcome, string? Suggested, int PagesChecked, Counts Automated, int EvidenceCount);

    private sealed record Checklist(int Total, int Checked, DateTimeOffset? LockedAt, List<Item> Criteria);

    private sealed record Result(string Outcome, string? Note, string? UpdatedBy);

    private sealed record PageResult(string Url, Result Result, Counts Automated);

    private sealed record AutomatedIssue(long Id, string RuleId);

    private sealed record Automated(int Violations, List<AutomatedIssue> Issues);

    private sealed record Evidence(long Id, string Kind, string? PageUrl, string Value, string? ContentType);

    private sealed record Change(string? PageUrl, string Outcome, bool NoteChanged, string? User);

    private sealed record ManualIssue(long Id);

    private sealed record CriterionResult(
        string Outcome, bool Locked, Result Own, List<PageResult> Pages, Automated Automated, List<Evidence> Evidence, List<Change> History, List<ManualIssue> Issues);

    private sealed record Criterion(string Number);

    private sealed record ListItem(long Id, Guid? ScanId, string Help, string Impact, string Source, Guid? AuditId, List<Criterion> Criteria);

    private sealed record IssueList(List<ListItem> Items, int Total, List<Criterion> Criteria);

    private sealed record State(string? Note);

    private sealed record IssueDetail(string Source, string? Selector, string? AuditName, State State);

    private sealed record Sample(DateTimeOffset? FrozenAt);

    private sealed record LockedAudit(string Status, DateTimeOffset? LockedAt, string? LockedBy, Sample Sample);
}
