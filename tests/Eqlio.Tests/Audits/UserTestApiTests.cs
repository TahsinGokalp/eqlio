using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>
/// Assistive technology and user test sessions through the API: recording a session with its tasks, consent for the
/// disability category, evidence files, issues from observations, locking, and the anonymous report.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class UserTestApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_session_is_recorded_with_its_tasks_and_an_issue_is_opened_from_an_observation()
    {
        var (project, audit) = await AuditAsync("wcag");
        var created = await CreateAsync(project, audit, Session("Tester A", tasks:
        [
            new { title = "Sign in", outcome = "completed", observation = (string?)null },
            new { title = "Submit the contact form", outcome = "notCompleted", observation = (string?)"The error message is not announced." },
        ]));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var session = (await created.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.Equal(("Tester A", "screenReader", "NVDA", "2024.4", "Firefox 133", "Windows 11"),
            (session.Tester, session.AssistiveTechnology, session.AssistiveTechnologyName, session.AssistiveTechnologyVersion, session.Browser, session.OperatingSystem));
        Assert.Equal(["completed", "notCompleted"], session.Tasks.Select(t => t.Outcome));

        var form = session.Tasks[1];
        var issue = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}/issues",
            new { taskId = form.Id, criterion = "4.1.3", title = "Form errors are not announced", pageUrl = "https://example.com/contact", impact = "serious", note = form.Observation });
        Assert.Equal(HttpStatusCode.Created, issue.StatusCode);
        var withIssue = (await issue.Content.ReadFromJsonAsync<SessionDto>())!;
        var recorded = Assert.Single(withIssue.Issues);
        Assert.Equal((form.Id, "4.1.3", "open"), (recorded.TaskId, recorded.Criterion, recorded.Status));

        // The issue is a manual issue of the project that names the session it came from.
        var detail = (await admin.Http.GetFromJsonAsync<IssueDetail>($"/api/issues/{recorded.Id}"))!;
        Assert.Equal(("manual", session.Id, audit, "https://example.com/contact"), (detail.Source, detail.TestSessionId, detail.AuditId, detail.PageUrl));

        // A criterion outside the audit, or a task of another session, is refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}/issues",
            new { criterion = "9.9.9", title = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}/issues",
            new { criterion = "4.1.3", title = "x", taskId = form.Id + 1000 })).StatusCode);

        // Changing the session keeps a task sent with its id, and so the issue's link to it.
        var changed = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}", Session("Tester A", tasks:
        [
            new { id = (long?)form.Id, title = "Submit the contact form", outcome = "struggled", observation = (string?)"Found the error after a while." },
        ]));
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var after = (await changed.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.Equal((form.Id, "struggled"), (Assert.Single(after.Tasks).Id, after.Tasks[0].Outcome));
        Assert.Equal(form.Id, Assert.Single(after.Issues).TaskId);

        var list = (await admin.Http.GetFromJsonAsync<ListDto>($"/api/projects/{project}/audits/{audit}/user-tests"))!;
        var summary = Assert.Single(list.Sessions);
        Assert.Equal((1, 1, 1), (summary.Tasks, summary.Struggled, summary.Issues));
        var coverage = Assert.Single(list.Coverage);
        Assert.Equal(("screenReader", "NVDA", "Firefox 133", 1), (coverage.AssistiveTechnology, coverage.AssistiveTechnologyName, coverage.Browser, coverage.Sessions));

        // Deleting the session keeps the issue without the link.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}")).StatusCode);
        Assert.Null((await admin.Http.GetFromJsonAsync<IssueDetail>($"/api/issues/{recorded.Id}"))!.TestSessionId);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("en301549")]
    [InlineData("turkeyLevelA")]
    public async Task Sessions_work_for_every_standard(string standard)
    {
        var (project, audit) = await AuditAsync(standard);
        var created = await CreateAsync(project, audit, Session("Tester B"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var session = (await created.Content.ReadFromJsonAsync<SessionDto>())!;
        var issue = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}/issues",
            new { criterion = "2.1.1", title = "The menu cannot be opened with the keyboard" });
        Assert.Equal(HttpStatusCode.Created, issue.StatusCode);
    }

    [Fact]
    public async Task A_disability_category_is_not_stored_without_consent()
    {
        var (project, audit) = await AuditAsync("wcag");

        var withoutConsent = await CreateAsync(project, audit, Session("Participant 1", participant: true, category: "vision", consent: false));
        Assert.Equal(HttpStatusCode.BadRequest, withoutConsent.StatusCode);
        Assert.Contains("disabilityCategory", await withoutConsent.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Nor for someone who is not a participant, even with consent.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await CreateAsync(project, audit, Session("Expert", participant: false, category: "vision", consent: true))).StatusCode);

        // Nothing was stored.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            Assert.False(await db.AuditTestSessions.AnyAsync(s => s.AuditId == audit));
        }

        var withConsent = await CreateAsync(project, audit, Session("Participant 1", participant: true, category: "vision", consent: true));
        Assert.Equal(HttpStatusCode.Created, withConsent.StatusCode);
        var session = (await withConsent.Content.ReadFromJsonAsync<SessionDto>())!;
        Assert.Equal(("vision", true), (session.DisabilityCategory, session.Consent));

        // Withdrawing consent while keeping the category is refused; withdrawing it without the category removes it.
        var path = $"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}";
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync(path, Session("Participant 1", participant: true, category: "vision", consent: false))).StatusCode);
        var withdrawn = await admin.PutAsync(path, Session("Participant 1", participant: true, category: null, consent: false));
        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
        Assert.Null((await withdrawn.Content.ReadFromJsonAsync<SessionDto>())!.DisabilityCategory);

        // The database refuses the category without consent too, whatever writes it.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.AuditTestSessions.SingleAsync(s => s.Id == session.Id);
            stored.DisabilityCategory = DisabilityCategory.Hearing;
            stored.Consent = false;
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Evidence_files_are_images_and_a_locked_audit_keeps_its_sessions()
    {
        var (project, audit) = await AuditAsync("wcag");
        var session = (await (await CreateAsync(project, audit, Session("Tester C"))).Content.ReadFromJsonAsync<SessionDto>())!;
        var path = $"/api/projects/{project}/audits/{audit}/user-tests/{session.Id}";

        var uploaded = await UploadAsync(path, Png, "nvda.png");
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var file = Assert.Single((await uploaded.Content.ReadFromJsonAsync<SessionDto>())!.Files);
        Assert.Equal(("nvda.png", "image/png"), (file.Name, file.ContentType));
        var download = await admin.Http.GetAsync($"{path}/files/{file.Id}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(Png, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(path, "not an image"u8.ToArray(), "notes.txt")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await CreateAsync(project, audit, Session("Tester D"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync(path, Session("Tester C"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"{path}/files/{file.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await UploadAsync(path, Png, "other.png")).StatusCode);
        // Issues can still be recorded, as from failed criteria.
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync($"{path}/issues", new { criterion = "2.1.1", title = "x" })).StatusCode);
        Assert.True((await admin.Http.GetFromJsonAsync<SessionDto>(path))!.Locked);
    }

    [Fact]
    public async Task The_report_numbers_testers_unless_asked_to_name_them()
    {
        var (project, audit) = await AuditAsync("wcag");
        await CreateAsync(project, audit, Session("Ayşe Yılmaz", participant: true, category: "vision", consent: true, tasks:
            [new { title = "Search for a service", outcome = "struggled", observation = (string?)"Results are not headings." }]));
        await CreateAsync(project, audit, Session("Mehmet Demir", technology: "magnifier", name: "ZoomText", browser: "Edge 131"));
        await CreateAsync(project, audit, Session("Ayşe Yılmaz", participant: true));

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var table = (await AuditTable.LoadAsync(db, audit, project, "en", CancellationToken.None))!;

        var anonymous = UserTestSummary.LoadAsync(db, audit, nameTesters: false, CancellationToken.None);
        var html = AuditReportHtml.Render(table, "en", DateTimeOffset.UnixEpoch, null, null, await anonymous).Html;
        Assert.DoesNotContain("Ayşe", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Mehmet", html, StringComparison.Ordinal);
        Assert.Contains("Session 1: Tester 1", html, StringComparison.Ordinal);
        Assert.Contains("Session 2: Tester 2", html, StringComparison.Ordinal);
        // The same person in another session keeps their number.
        Assert.Contains("Session 3: Tester 1", html, StringComparison.Ordinal);
        Assert.Contains("Vision", html, StringComparison.Ordinal);
        Assert.Contains("Screen magnifier: ZoomText", html, StringComparison.Ordinal);
        Assert.Contains("Coverage of assistive technology and browser combinations", html, StringComparison.Ordinal);

        var named = AuditReportHtml.Render(table, "tr", DateTimeOffset.UnixEpoch, null, null,
            await UserTestSummary.LoadAsync(db, audit, nameTesters: true, CancellationToken.None)).Html;
        Assert.Contains("Oturum 1: Ayşe Yılmaz", named, StringComparison.Ordinal);

        // An audit without sessions has no such section.
        Assert.DoesNotContain("user-tests", AuditReportHtml.Render(table, "en", DateTimeOffset.UnixEpoch, null).Html, StringComparison.Ordinal);

        // The report request keeps testers anonymous unless asked.
        var queued = (await (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "en" })).Content.ReadFromJsonAsync<ReportOnly>())!;
        Assert.False(queued.NameTesters);
        var withNames = (await (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "en", nameTesters = true })).Content.ReadFromJsonAsync<ReportOnly>())!;
        Assert.True(withNames.NameTesters);
        Assert.NotEqual(queued.Id, withNames.Id);
    }

    [Fact]
    public void Every_report_language_has_the_user_test_texts()
    {
        var keys = ReportText.For("en").Keys.Where(k => k.StartsWith("audit.ut.", StringComparison.Ordinal) || k.StartsWith("audit.userTests", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(keys);
        foreach (var language in ReportText.Languages)
        {
            var text = ReportText.For(language);
            Assert.All(keys, key => Assert.Contains(key, text.Keys));
            Assert.All(Enum.GetNames<AssistiveTechnologyKind>(), kind => Assert.Contains("audit.ut.at." + kind, text.Keys));
            Assert.All(Enum.GetNames<DisabilityCategory>(), category => Assert.Contains("audit.ut.category." + category, text.Keys));
        }
    }

    private static object Session(
        string tester,
        bool participant = false,
        string? category = null,
        bool consent = false,
        string technology = "screenReader",
        string name = "NVDA",
        string browser = "Firefox 133",
        object[]? tasks = null) => new
        {
            date = "2026-12-01",
            tester,
            participant,
            disabilityCategory = category,
            consent,
            assistiveTechnology = technology,
            assistiveTechnologyName = name,
            assistiveTechnologyVersion = "2024.4",
            browser,
            operatingSystem = "Windows 11",
            device = "Laptop",
            observations = (string?)null,
            tasks = tasks ?? [],
        };

    private Task<HttpResponseMessage> CreateAsync(Guid project, Guid audit, object body) =>
        admin.PostAsync($"/api/projects/{project}/audits/{audit}/user-tests", body);

    private async Task<(Guid Project, Guid Audit)> AuditAsync(string standard)
    {
        var project = (await (await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com/" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", standard });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private Task<HttpResponseMessage> UploadAsync(string sessionPath, byte[] content, string name)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", name);
        var request = new HttpRequestMessage(HttpMethod.Post, $"{sessionPath}/files") { Content = form };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    private sealed record IdOnly(Guid Id);

    private sealed record ReportOnly(Guid Id, bool NameTesters);

    private sealed record TaskDto(long Id, string Title, string? Outcome, string? Observation);

    private sealed record FileDto(long Id, string Name, string ContentType);

    private sealed record IssueDto(long Id, long? TaskId, string Criterion, string Status);

    private sealed record SessionDto(
        long Id,
        bool Locked,
        string Tester,
        string? DisabilityCategory,
        bool Consent,
        string AssistiveTechnology,
        string? AssistiveTechnologyName,
        string? AssistiveTechnologyVersion,
        string? Browser,
        string? OperatingSystem,
        List<TaskDto> Tasks,
        List<FileDto> Files,
        List<IssueDto> Issues);

    private sealed record SummaryDto(long Id, int Tasks, int Struggled, int Issues);

    private sealed record CoverageDto(string AssistiveTechnology, string? AssistiveTechnologyName, string? Browser, int Sessions);

    private sealed record ListDto(List<SummaryDto> Sessions, List<CoverageDto> Coverage);

    private sealed record IssueDetail(string Source, long? TestSessionId, Guid? AuditId, string? PageUrl);
}
