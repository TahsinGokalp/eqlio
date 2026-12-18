using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Eqlio.Core.Wcag;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>
/// The audit workspace through the API: test steps, findings, two people working at once, assignments, the second
/// person's confirmation, retest rounds and templates.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AuditWorkspaceApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Password = "a long enough password";
    private const string Home = "https://example.com/";
    private const string Contact = "https://example.com/contact";

    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    private EqlioApp app = null!;
    private TestClient admin = null!;
    private TestClient member = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
        member = await InviteAsync("member@example.org", "member");
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public void Every_criterion_at_level_A_and_AA_has_test_steps_and_none_at_AAA()
    {
        var catalog = AuditStepCatalog.Current;
        foreach (var version in WcagCatalog.Versions)
        {
            foreach (var criterion in WcagCatalog.For(version, "AA"))
            {
                var steps = catalog.For(criterion.Number);
                Assert.True(steps.Count >= 2, $"{criterion.Number} has {steps.Count} steps");
                Assert.Equal(steps.Count, steps.Select(s => s.Id).Distinct().Count());
                Assert.All(steps, s => Assert.All(s.Tools, tool => Assert.Contains(tool, AuditStepCatalog.Tools)));
                Assert.All(steps, s => Assert.NotEmpty(s.Tools));
            }
        }

        Assert.Equal(56, catalog.Criteria.Count);
        Assert.Contains("4.1.1", catalog.Criteria.Keys);
        Assert.All(catalog.Criteria.Keys, number => Assert.NotEqual("AAA", WcagCatalog.Find(number)!.Level));
    }

    [Fact]
    public void Every_language_words_every_step()
    {
        var root = Path.Combine(RepositoryRoot(), "web", "src", "locales");
        var languages = Directory.GetDirectories(root).Select(Path.GetFileName).ToList();
        Assert.Equal(9, languages.Count);
        foreach (var language in languages)
        {
            using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, language!, "auditSteps.json")));
            foreach (var (number, steps) in AuditStepCatalog.Current.Criteria)
            {
                var criterion = file.RootElement.GetProperty("c" + number.Replace('.', '_'));
                foreach (var step in steps)
                {
                    var texts = criterion.GetProperty(step.Id);
                    Assert.False(string.IsNullOrWhiteSpace(texts.GetProperty("do").GetString()), $"{language} {number} {step.Id} do");
                    Assert.False(string.IsNullOrWhiteSpace(texts.GetProperty("expect").GetString()), $"{language} {number} {step.Id} expect");
                }
            }
        }
    }

    [Fact]
    public async Task An_audit_is_done_in_the_workspace_locked_and_checked_again_in_a_retest_round_that_the_report_compares()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, Home, Contact);

        var workspace = await WorkspaceAsync(project, audit);
        Assert.Equal(55, workspace.Criteria.Count);
        Assert.All(workspace.Criteria, c => Assert.True(c.Steps >= 2));
        Assert.Equal([Home, Contact], workspace.Pages.Select(p => p.Url));

        // The steps of 1.1.1 on the home page: one fails, so the steps suggest a failure.
        var detail = await DetailAsync(project, audit, "1.1.1", Home);
        Assert.Equal("notChecked", detail.Suggested);
        foreach (var step in detail.Steps)
        {
            var outcome = step.Id == detail.Steps[0].Id ? "fail" : "pass";
            var saved = await StepAsync(admin, project, audit, "1.1.1", step.Id, Home, outcome, "Checked", 0);
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        }

        detail = await DetailAsync(project, audit, "1.1.1", Home);
        Assert.Equal("fail", detail.Suggested);
        Assert.All(detail.Steps, s => Assert.Equal(1, s.Result.Version));
        Assert.Equal([App.AdminEmail], detail.CheckedBy);

        var result = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/1.1.1/result",
            new { pageUrl = Home, outcome = "fail", note = "Logo has no text alternative", version = 0 });
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);

        // A finding on two pages, with whom it affects and how to fix it.
        var finding = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/1.1.1/findings", new
        {
            title = "Logo has no text alternative",
            severity = "serious",
            affectedUsers = new[] { "blind", "lowVision" },
            stepsToReproduce = "Open the page with a screen reader and move to the logo.",
            recommendation = "Give the logo an alt text with the organisation's name.",
            pages = new[] { Contact, Home },
        });
        Assert.Equal(HttpStatusCode.Created, finding.StatusCode);
        var created = (await finding.Content.ReadFromJsonAsync<Finding>(Json))!;
        Assert.Equal([Home, Contact], created.Pages);
        Assert.Null(created.Retest);

        var invalid = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/1.1.1/findings",
            new { title = "x", severity = "huge", affectedUsers = new[] { "everyone" }, pages = new[] { "https://example.com/elsewhere" } });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var errors = await invalid.Content.ReadAsStringAsync();
        Assert.Contains("severity", errors);
        Assert.Contains("affectedUsers", errors);
        Assert.Contains("pages", errors);

        // Every other criterion passes as a whole.
        foreach (var item in workspace.Criteria.Where(c => c.Number != "1.1.1"))
        {
            var set = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{item.Number}/result", new { outcome = "pass" });
            Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/retest", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null)).StatusCode);
        var locked = await StepAsync(admin, project, audit, "1.1.1", detail.Steps[0].Id, Home, "pass", null, 1);
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Contains("locked", await locked.Content.ReadAsStringAsync());

        // The retest round takes the standard, the sample and the findings.
        var retest = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/retest", null);
        Assert.Equal(HttpStatusCode.Created, retest.StatusCode);
        var round = (await retest.Content.ReadFromJsonAsync<AuditDetails>(Json))!;
        Assert.Equal(2, round.Round);
        Assert.Equal(audit, round.PreviousAuditId);
        Assert.Equal("Audit – retest 2", round.Name);
        Assert.Equal([Home, Contact], round.Sample.Pages.Select(p => p.Url));
        Assert.Equal(round.Id, (await admin.Http.GetFromJsonAsync<AuditDetails>($"/api/projects/{project}/audits/{audit}", Json))!.NextAuditId);

        // Criteria that passed keep their results; the failed one is checked again.
        var roundWorkspace = await WorkspaceAsync(project, round.Id);
        Assert.Equal("notChecked", roundWorkspace.Criteria.Single(c => c.Number == "1.1.1").Outcome);
        Assert.Equal("pass", roundWorkspace.Criteria.Single(c => c.Number == "1.4.3").Outcome);

        var carried = Assert.Single((await admin.Http.GetFromJsonAsync<List<Finding>>($"/api/projects/{project}/audits/{round.Id}/findings", Json))!);
        Assert.Equal("pending", carried.Retest);
        Assert.Equal(created.Id, carried.PreviousId);
        Assert.Equal(["blind", "lowVision"], carried.AffectedUsers);

        var fixedFinding = await admin.PutAsync($"/api/projects/{project}/audits/{round.Id}/findings/{carried.Id}/retest",
            new { retest = "fixed", version = carried.Version });
        Assert.Equal(HttpStatusCode.OK, fixedFinding.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{round.Id}/criteria/1.1.1/result",
            new { outcome = "pass" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{round.Id}/criteria/1.4.3/result",
            new { outcome = "fail" })).StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var table = (await AuditTable.LoadAsync(db, round.Id, project, "en", CancellationToken.None))!;
        var comparison = Assert.IsType<AuditRoundComparison>(table.Comparison);
        Assert.Equal(1, comparison.CriteriaFixed);
        Assert.Equal(1, comparison.CriteriaNewlyFailing);
        Assert.Equal(1, comparison.FindingsFixed);
        Assert.Equal(0, comparison.FindingsPending);
        Assert.Equal(1, comparison.Before.Failed);
        Assert.Equal(2, comparison.Changes.Count);
        Assert.Equal(FindingRetest.Fixed, Assert.Single(table.Findings!).Retest);

        var html = AuditReportHtml.Render(table, "en", DateTimeOffset.UnixEpoch, null).Html;
        Assert.Contains("Comparison with the previous round", html, StringComparison.Ordinal);
        Assert.Contains("Criteria: 1 fixed, 0 still failing, 1 newly failing.", html, StringComparison.Ordinal);
        Assert.Contains("Carried-over findings: 1 fixed, 0 still there, 0 not checked again.", html, StringComparison.Ordinal);
        Assert.Contains("Finding 1: Logo has no text alternative", html, StringComparison.Ordinal);
        Assert.Contains("Blind people, People with low vision", html, StringComparison.Ordinal);
        var turkish = AuditReportHtml.Render(table, "tr", DateTimeOffset.UnixEpoch, null).Html;
        Assert.Contains("Önceki turla karşılaştırma", turkish, StringComparison.Ordinal);

        // The first round's report has its findings and who checked each criterion.
        var first = (await AuditTable.LoadAsync(db, audit, project, "en", CancellationToken.None))!;
        Assert.Null(first.Comparison);
        Assert.Equal([App.AdminEmail], first.Criteria.Single(c => c.Number == "1.1.1").CheckedBy);
        Assert.Contains("Geprüft von: " + App.AdminEmail, AuditReportHtml.Render(first, "de", DateTimeOffset.UnixEpoch, null).Html, StringComparison.Ordinal);

        var tableJson = await admin.Http.GetStringAsync($"/api/projects/{project}/audits/{round.Id}/table/export?format=json");
        Assert.Contains("\"comparison\"", tableJson, StringComparison.Ordinal);
        Assert.Contains("\"findings\"", tableJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Two_people_changing_the_same_step_lose_nothing()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, Home);
        var step = (await DetailAsync(project, audit, "2.1.1", Home)).Steps[0].Id;

        // Both opened the step at version 0; the first save wins, the second is refused with the first one's result.
        var first = await StepAsync(admin, project, audit, "2.1.1", step, Home, "pass", "Every control works with the keyboard", 0);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var second = await StepAsync(member, project, audit, "2.1.1", step, Home, "fail", "The menu cannot be opened", 0);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = JsonDocument.Parse(await second.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("conflict", problem.GetProperty("code").GetString());
        var current = problem.GetProperty("current");
        Assert.Equal("pass", current.GetProperty("outcome").GetString());
        Assert.Equal("Every control works with the keyboard", current.GetProperty("note").GetString());
        Assert.Equal(1, current.GetProperty("version").GetInt32());
        Assert.Equal(App.AdminEmail, current.GetProperty("updatedBy").GetString());

        var stored = (await DetailAsync(project, audit, "2.1.1", Home)).Steps[0].Result;
        Assert.Equal("Every control works with the keyboard", stored.Note);

        // Having seen it, the second person keeps both notes.
        var merged = await StepAsync(member, project, audit, "2.1.1", step, Home, "fail", "Every control works with the keyboard\nThe menu cannot be opened", 1);
        Assert.Equal(HttpStatusCode.OK, merged.StatusCode);
        stored = (await DetailAsync(project, audit, "2.1.1", Home)).Steps[0].Result;
        Assert.Equal(2, stored.Version);
        Assert.Equal("member@example.org", stored.UpdatedBy);
        Assert.Contains("The menu cannot be opened", stored.Note);
        Assert.Contains("Every control works with the keyboard", stored.Note);

        // Saved at the same moment from the same version: one is saved, the other refused, and the stored one is one of them.
        var other = (await DetailAsync(project, audit, "2.1.1", Home)).Steps[1].Id;
        var together = await Task.WhenAll(
            StepAsync(admin, project, audit, "2.1.1", other, Home, "pass", "admin", 0),
            StepAsync(member, project, audit, "2.1.1", other, Home, "fail", "member", 0));
        Assert.Single(together, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(together, r => r.StatusCode == HttpStatusCode.Conflict);
        var winner = together.Single(r => r.StatusCode == HttpStatusCode.OK);
        var saved = (await winner.Content.ReadFromJsonAsync<StepResult>(Json))!;
        Assert.Equal(saved.Note, (await DetailAsync(project, audit, "2.1.1", Home)).Steps[1].Result.Note);
    }

    [Fact]
    public async Task Two_people_changing_the_same_result_or_finding_lose_nothing()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, Home);
        var path = $"/api/projects/{project}/audits/{audit}/criteria/1.4.3/result";

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync(path, new { pageUrl = Home, outcome = "pass", note = "admin", version = 0 })).StatusCode);
        var refused = await member.PutAsync(path, new { pageUrl = Home, outcome = "fail", note = "member", version = 0 });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("admin", JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("current").GetProperty("note").GetString());
        Assert.Equal(HttpStatusCode.OK, (await member.PutAsync(path, new { pageUrl = Home, outcome = "fail", note = "admin; member", version = 1 })).StatusCode);

        var created = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.3/findings", new { title = "Low contrast" });
        var finding = (await created.Content.ReadFromJsonAsync<Finding>(Json))!;
        Assert.Equal("serious", finding.Severity);
        var findingPath = $"/api/projects/{project}/audits/{audit}/findings/{finding.Id}";
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync(findingPath,
            new { title = "Low contrast in the footer", severity = "moderate", version = finding.Version })).StatusCode);
        var stale = await member.PutAsync(findingPath, new { title = "Low contrast", severity = "serious", version = finding.Version });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Low contrast in the footer",
            JsonDocument.Parse(await stale.Content.ReadAsStringAsync()).RootElement.GetProperty("current").GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_second_person_confirms_results_and_locking_waits_for_it()
    {
        var (project, audit) = await AuditAsync(new { requireSecondReview = true });
        await SampleAsync(project, audit, Home);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.2/result", new { outcome = "pass" })).StatusCode);

        var unchecked1 = await member.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.1/review", null);
        Assert.Equal(HttpStatusCode.BadRequest, unchecked1.StatusCode);
        var own = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.2/review", null);
        Assert.Equal(HttpStatusCode.BadRequest, own.StatusCode);
        Assert.Equal("ownResults", (await DetailAsync(project, audit, "2.4.2", null, admin)).Review.Reason);
        Assert.True((await DetailAsync(project, audit, "2.4.2", null)).Review.CanReview);

        var pending = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null);
        Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);
        Assert.Contains("reviewPending", await pending.Content.ReadAsStringAsync());

        var reviewed = await member.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.2/review", null);
        Assert.Equal(HttpStatusCode.OK, reviewed.StatusCode);
        Assert.Equal("member@example.org", (await WorkspaceAsync(project, audit)).Criteria.Single(c => c.Number == "2.4.2").ReviewedBy);

        // A change of the results needs a new confirmation.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.2/result",
            new { outcome = "pass", note = "Every page has a title" })).StatusCode);
        Assert.Null((await WorkspaceAsync(project, audit)).Criteria.Single(c => c.Number == "2.4.2").ReviewedBy);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await member.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/2.4.2/review", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null)).StatusCode);
    }

    [Fact]
    public async Task Criteria_and_pages_are_assigned_to_people_who_work_on_the_project()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, Home, Contact);
        var viewer = await InviteAsync("viewer@example.org", "viewer");
        var people = (await admin.Http.GetFromJsonAsync<List<Person>>($"/api/issues/assignees?project={project}", Json))!;
        var memberId = people.Single(p => p.Email == "member@example.org").Id;

        var assigned = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/assignments", new { criterion = "1.4.3", userId = memberId });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/assignments",
            new { pageUrl = Contact, userId = memberId })).StatusCode);
        var workspace = await WorkspaceAsync(project, audit);
        Assert.Equal("member@example.org", workspace.Criteria.Single(c => c.Number == "1.4.3").Assignee?.Email);
        Assert.Equal("member@example.org", workspace.Pages.Single(p => p.Url == Contact).Assignee?.Email);
        Assert.Null(workspace.Pages.Single(p => p.Url == Home).Assignee);

        var viewerId = (await viewer.Http.GetFromJsonAsync<Session>("/api/session", Json))!.User!.Id;
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/assignments",
            new { criterion = "1.4.3", userId = viewerId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/assignments",
            new { criterion = "1.4.3", pageUrl = Home, userId = memberId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PutAsync($"/api/projects/{project}/audits/{audit}/assignments",
            new { criterion = "1.4.3" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/assignments", new { criterion = "1.4.3" })).StatusCode);
        Assert.Null((await WorkspaceAsync(project, audit)).Criteria.Single(c => c.Number == "1.4.3").Assignee);
    }

    [Fact]
    public async Task A_template_starts_audits_with_its_standard_and_settings()
    {
        var created = await admin.PostAsync("/api/audit-templates", new
        {
            name = "EN 301 549 with review", standard = "en301549", checklistVersion = "3.2.1", randomCount = 8, requireSecondReview = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var template = (await created.Content.ReadFromJsonAsync<Template>(Json))!;
        Assert.Equal("2.1", template.WcagVersion);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/audit-templates", new { name = "EN 301 549 with review" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/audit-templates", new { name = "Too many", randomCount = 99 })).StatusCode);
        Assert.Single((await admin.Http.GetFromJsonAsync<List<Template>>("/api/audit-templates", Json))!);

        var (project, audit) = await AuditAsync(new { templateId = template.Id });
        var details = (await admin.Http.GetFromJsonAsync<AuditDetails>($"/api/projects/{project}/audits/{audit}", Json))!;
        Assert.Equal("en301549", details.Standard);
        Assert.True(details.RequireSecondReview);
        Assert.Equal(8, details.Sample.RandomCount);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/audit-templates/{template.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/audit-templates/{template.Id}")).StatusCode);
        // The audit keeps its settings.
        Assert.True((await admin.Http.GetFromJsonAsync<AuditDetails>($"/api/projects/{project}/audits/{audit}", Json))!.RequireSecondReview);
    }

    [Fact]
    public async Task Evidence_belongs_to_a_test_step()
    {
        var (project, audit) = await AuditAsync();
        await SampleAsync(project, audit, Home);
        var step = (await DetailAsync(project, audit, "1.4.3", Home)).Steps[0].Id;
        var form = new MultipartFormDataContent
        {
            { new StringContent("selector"), "kind" },
            { new StringContent("footer p"), "value" },
            { new StringContent(Home), "pageUrl" },
            { new StringContent(step), "step" },
        };
        var response = await SendFormAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.3/evidence", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(step, Assert.Single((await DetailAsync(project, audit, "1.4.3", Home)).Evidence).Step);

        var unknown = new MultipartFormDataContent
        {
            { new StringContent("selector"), "kind" },
            { new StringContent("footer p"), "value" },
            { new StringContent("noSuchStep"), "step" },
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await SendFormAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.3/evidence", unknown)).StatusCode);
    }

    private Task<HttpResponseMessage> SendFormAsync(string path, MultipartFormDataContent form)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        request.Headers.Add(Eqlio.Api.Accounts.AccountServices.AntiforgeryHeaderName, admin.Cookie(Eqlio.Api.Accounts.AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    private static Task<HttpResponseMessage> StepAsync(
        TestClient client, Guid project, Guid audit, string criterion, string step, string? pageUrl, string outcome, string? note, int? version) =>
        client.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/steps/{step}", new { pageUrl, outcome, note, version });

    private async Task<(Guid Project, Guid Audit)> AuditAsync(object? extra = null)
    {
        var project = (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = Home })).Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var body = new Dictionary<string, object?> { ["name"] = "Audit", ["wcagVersion"] = null, ["wcagLevel"] = null };
        if (extra is null)
        {
            body["wcagVersion"] = "2.2";
            body["wcagLevel"] = "AA";
        }
        else
        {
            foreach (var property in extra.GetType().GetProperties())
            {
                body[property.Name] = property.GetValue(extra);
            }

            if (!body.ContainsKey("templateId"))
            {
                body["wcagVersion"] = "2.2";
                body["wcagLevel"] = "AA";
            }
        }

        var created = await admin.PostAsync($"/api/projects/{project}/audits", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private async Task SampleAsync(Guid project, Guid audit, params string[] urls)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages = urls.Select(url => new { url, pageType = "other", reason = "manual" }) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Workspace> WorkspaceAsync(Guid project, Guid audit) =>
        (await admin.Http.GetFromJsonAsync<Workspace>($"/api/projects/{project}/audits/{audit}/workspace", Json))!;

    private async Task<Detail> DetailAsync(Guid project, Guid audit, string criterion, string? page, TestClient? client = null) =>
        (await (client ?? member).Http.GetFromJsonAsync<Detail>(
            $"/api/projects/{project}/audits/{audit}/workspace/criteria/{criterion}?page={Uri.EscapeDataString(page ?? string.Empty)}", Json))!;

    private async Task<TestClient> InviteAsync(string email, string role)
    {
        var invited = await admin.PostAsync("/api/users", new { email, role });
        Assert.Equal(HttpStatusCode.Created, invited.StatusCode);
        var link = JsonDocument.Parse(await invited.Content.ReadAsStringAsync()).RootElement.GetProperty("link").GetString()!;
        var client = app.NewClient();
        await client.StartSessionAsync();
        var accepted = await client.PostAsync("/api/invitations/accept", new { token = link[(link.IndexOf('#') + 1)..], password = Password });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        return client;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    private static class App
    {
        public const string AdminEmail = EqlioApp.AdminEmail;
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Person(Guid Id, string Email);

    private sealed record SessionUser(Guid Id);

    private sealed record Session(SessionUser? User);

    private sealed record WorkspaceItem(string Number, string Outcome, int Steps, Person? Assignee, string? ReviewedBy);

    private sealed record WorkspacePage(string Url, Person? Assignee);

    private sealed record Workspace(List<WorkspacePage> Pages, List<WorkspaceItem> Criteria);

    private sealed record StepResult(string Outcome, string? Note, int Version, string? UpdatedBy);

    private sealed record Step(string Id, List<string> Tools, StepResult Result);

    private sealed record Review(bool Required, string? ReviewedBy, bool CanReview, string? Reason);

    private sealed record Evidence(long Id, string? Step);

    private sealed record Detail(string Suggested, List<Step> Steps, StepResult Result, Review Review, List<Evidence> Evidence, List<string> CheckedBy);

    private sealed record Finding(long Id, string Severity, List<string> AffectedUsers, List<string> Pages, long? PreviousId, string? Retest, int Version);

    private sealed record SamplePage(string Url);

    private sealed record Sample(int? RandomCount, List<SamplePage> Pages);

    private sealed record AuditDetails(
        Guid Id, string Name, string Standard, Sample Sample, bool RequireSecondReview, int Round, Guid? PreviousAuditId, Guid? NextAuditId);

    private sealed record Template(Guid Id, string WcagVersion);
}
