using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Audits;

/// <summary>
/// Accessibility statements through the API: drafted from a completed audit only, with the audit's failed criteria
/// listed as not accessible, full compliance declared only with an explicit confirmation, and files only once the
/// mandatory content is there.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class StatementApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_statement_is_drafted_from_a_completed_audit_with_its_failed_criteria()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project, "A");
        await ResultAsync(project, audit, "1.1.1", "fail", "Logo without a text alternative");
        await ResultAsync(project, audit, "2.1.1", "pass", null);

        // Not before the audit is completed and locked.
        var early = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/statements", new { template = "eu" });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("notCompleted", (await early.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        await LockAsync(project, audit);
        var created = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/statements", new { template = "eu", language = "de" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var statement = (await created.Content.ReadFromJsonAsync<Statement>())!;
        Assert.Equal(("eu", "de"), (statement.Template, statement.Language));
        Assert.Equal("partial", statement.Suggested);
        Assert.Equal("partial", statement.Content.Status);
        Assert.True(statement.FullNeedsConfirmation);
        var item = Assert.Single(statement.Content.NonCompliances);
        Assert.Equal("1.1.1", item.Criterion);
        Assert.Equal("Nicht-Text-Inhalt: Logo without a text alternative", item.Text);
        Assert.Equal("den Web Content Accessibility Guidelines (WCAG) 2.2, Konformitätsstufe A", statement.Content.Standard);
        Assert.Equal(1, statement.Audit.Summary.Failed);
        Assert.Contains("organisation", statement.Missing);
        Assert.Contains("legislation", statement.Missing);
        Assert.Contains("feedback", statement.Missing);
        Assert.Contains("enforcementBody", statement.Missing);

        // Templates keep to their languages; the German template has a basis.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/statements", new { template = "unitedKingdom", language = "de" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/statements", new { template = "eu", basis = "bfsg" })).StatusCode);
        var german = await CreateAsync(project, audit, new { template = "germany" });
        Assert.Equal(("de", "bitv"), (german.Language, german.Content.Basis));
        Assert.Equal("https://www.schlichtungsstelle-bgg.de/", german.Content.EnforcementUrl);
        var bfsg = await CreateAsync(project, audit, new { template = "germany", basis = "bfsg" });
        Assert.Null(bfsg.Content.Status);
        Assert.Null(bfsg.Suggested);
        Assert.Contains("serviceDescription", bfsg.Missing);
        Assert.DoesNotContain("status", bfsg.Missing);
        var uk = await CreateAsync(project, audit, new { template = "unitedKingdom" });
        Assert.Equal("en", uk.Language);

        var list = await admin.Http.GetFromJsonAsync<List<JsonElement>>($"/api/projects/{project}/audits/{audit}/statements");
        Assert.Equal(4, list!.Count);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/audits/{audit}/statements/{statement.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/projects/{project}/audits/{audit}/statements")).StatusCode);
    }

    [Fact]
    public async Task Full_compliance_needs_an_explicit_confirmation_while_criteria_are_not_evaluated()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project, "A");
        await ResultAsync(project, audit, "1.1.1", "pass", null);
        await LockAsync(project, audit);
        var statement = await CreateAsync(project, audit, new { template = "unitedKingdom" });

        // Nothing failed but most criteria are not evaluated: no status is suggested or set.
        Assert.Null(statement.Suggested);
        Assert.Null(statement.Content.Status);
        Assert.True(statement.FullNeedsConfirmation);
        Assert.True(statement.Audit.Summary.NotEvaluated > 0);

        var content = Complete() with { Status = "full" };
        var refused = await UpdateAsync(project, audit, statement.Id, content, null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("confirmationRequired", problem.GetProperty("code").GetString());
        Assert.Equal(statement.Audit.Summary.NotEvaluated, problem.GetProperty("notEvaluated").GetInt32());
        Assert.Null((await ShowAsync(project, audit, statement.Id)).Content.Status);

        Assert.Equal(HttpStatusCode.Conflict, (await UpdateAsync(project, audit, statement.Id, content, false)).StatusCode);

        var confirmed = await UpdateAsync(project, audit, statement.Id, content, true);
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var saved = (await confirmed.Content.ReadFromJsonAsync<Statement>())!;
        Assert.Equal("full", saved.Content.Status);
        Assert.NotNull(saved.FullConfirmedAt);

        // Confirmed once; saving again keeps it. Another status clears the confirmation.
        Assert.Equal(HttpStatusCode.OK, (await UpdateAsync(project, audit, statement.Id, content with { Organisation = "Example Council" }, null)).StatusCode);
        var partial = (await (await UpdateAsync(project, audit, statement.Id, content with { Status = "partial" }, null)).Content.ReadFromJsonAsync<Statement>())!;
        Assert.Null(partial.FullConfirmedAt);
        Assert.Equal(HttpStatusCode.Conflict, (await UpdateAsync(project, audit, statement.Id, content, null)).StatusCode);
    }

    [Fact]
    public async Task Full_compliance_is_suggested_only_when_every_criterion_is_met_and_still_chosen_by_a_person()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project, "A");
        var criteria = (await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/checklist"))
            .GetProperty("criteria").EnumerateArray().Select(c => c.GetProperty("number").GetString()!).ToList();
        foreach (var number in criteria)
        {
            await ResultAsync(project, audit, number, number == "1.2.1" ? "notApplicable" : "pass", null);
        }

        await LockAsync(project, audit);
        var statement = await CreateAsync(project, audit, new { template = "eu" });
        Assert.Equal("full", statement.Suggested);
        Assert.False(statement.FullNeedsConfirmation);
        Assert.Null(statement.Content.Status);
        Assert.Empty(statement.Content.NonCompliances);
        Assert.Contains("status", statement.Missing);

        var saved = await UpdateAsync(project, audit, statement.Id, Complete() with { Status = "full" }, null);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Null((await saved.Content.ReadFromJsonAsync<Statement>())!.FullConfirmedAt);
    }

    [Fact]
    public async Task Content_is_checked_and_files_need_the_mandatory_content()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project, "AA");
        await ResultAsync(project, audit, "1.4.3", "fail", null);
        await LockAsync(project, audit);
        var statement = await CreateAsync(project, audit, new { template = "eu" });

        var bad = await UpdateAsync(project, audit, statement.Id, Complete() with
        {
            FeedbackUrl = "javascript:alert(1)",
            ContactEmail = "not an address",
            NonCompliances = [new Item("9.9.9", "Unknown")],
        }, null);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var errors = (await bad.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("feedbackUrl", out _));
        Assert.True(errors.TryGetProperty("contactEmail", out _));
        Assert.True(errors.TryGetProperty("nonCompliances", out _));

        // Without the mandatory content, no files.
        var early = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "statement", statementId = statement.Id });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        var problem = await early.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("incomplete", problem.GetProperty("code").GetString());
        Assert.Contains("organisation", problem.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));

        // A partial status with nothing listed is not complete either.
        var empty = (await (await UpdateAsync(project, audit, statement.Id, Complete() with { Status = "partial", NonCompliances = [] }, null))
            .Content.ReadFromJsonAsync<Statement>())!;
        Assert.Equal(["nonAccessibleContent"], empty.Missing);

        var complete = (await (await UpdateAsync(project, audit, statement.Id, Complete() with
        {
            Status = "partial",
            NonCompliances = [new Item("1.4.3", "  Grey text on the search page has too little contrast  ")],
        }, null)).Content.ReadFromJsonAsync<Statement>())!;
        Assert.Empty(complete.Missing);
        Assert.Equal("Grey text on the search page has too little contrast", complete.Content.NonCompliances[0].Text);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "statement", statementId = statement.Id, lang = "de" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "statement" })).StatusCode);
        var queued = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "statement", statementId = statement.Id });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var report = (await queued.Content.ReadFromJsonAsync<JsonElement>());
        Assert.Equal("statement", report.GetProperty("kind").GetString());
        Assert.Equal(statement.Id, report.GetProperty("statementId").GetGuid());

        // A statement's files are listed with it, not with the audit's reports.
        var files = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/reports?statementId={statement.Id}");
        Assert.Single(files.GetProperty("items").EnumerateArray());
        var reports = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/reports");
        Assert.Empty(reports.GetProperty("items").EnumerateArray());

        // Removing the statement removes its files.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}/statements/{statement.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/audit-reports/{report.GetProperty("id").GetGuid()}")).StatusCode);
    }

    private static Content Complete() => new(
        Organisation: "Example Council",
        Scope: "https://example.com/",
        Legislation: "the Web Accessibility Act",
        Standard: "EN 301 549 V3.2.1",
        Status: null,
        NonCompliances: [new Item("1.1.1", "The logo has no text alternative")],
        FeedbackUrl: "https://example.com/feedback",
        ContactEmail: "access@example.com",
        EnforcementBody: "Enforcement Agency",
        EnforcementUrl: "https://agency.example/");

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task<Guid> AuditAsync(Guid project, string level) =>
        (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", wcagVersion = "2.2", wcagLevel = level }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task ResultAsync(Guid project, Guid audit, string criterion, string outcome, string? note)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/result", new { outcome, note });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task LockAsync(Guid project, Guid audit) =>
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", new { })).StatusCode);

    private async Task<Statement> CreateAsync(Guid project, Guid audit, object body)
    {
        var response = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/statements", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Statement>())!;
    }

    private async Task<Statement> ShowAsync(Guid project, Guid audit, Guid statement) =>
        (await admin.Http.GetFromJsonAsync<Statement>($"/api/projects/{project}/audits/{audit}/statements/{statement}"))!;

    private Task<HttpResponseMessage> UpdateAsync(Guid project, Guid audit, Guid statement, Content content, bool? confirm) =>
        admin.PutAsync($"/api/projects/{project}/audits/{audit}/statements/{statement}", new { content, confirmFullCompliance = confirm });

    private sealed record IdOnly(Guid Id);

    private sealed record Item(string? Criterion, string Text);

    private sealed record Content(
        string? Organisation,
        string? Scope,
        string? Legislation,
        string? Standard,
        string? Status,
        List<Item> NonCompliances,
        string? FeedbackUrl,
        string? ContactEmail,
        string? EnforcementBody,
        string? EnforcementUrl,
        string? Basis = null,
        string? SiteName = "Example",
        string? PreparedOn = "2026-12-04",
        string? ServiceDescription = null,
        string? EnforcementContact = null);

    private sealed record Summary(int Total, int Passed, int Failed, int NotApplicable, int NotEvaluated);

    private sealed record AuditFacts(Summary Summary, int SamplePages);

    private sealed record Statement(
        Guid Id,
        string Template,
        string Language,
        Content Content,
        DateTimeOffset? FullConfirmedAt,
        AuditFacts Audit,
        string? Suggested,
        bool FullNeedsConfirmation,
        List<string> Missing);
}
