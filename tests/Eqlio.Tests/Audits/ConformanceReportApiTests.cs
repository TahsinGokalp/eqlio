using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Audits;

/// <summary>
/// Accessibility conformance reports through the API: drafted from a completed audit only, with the audit's levels
/// suggested and never chosen for a person, and files only once every criterion has a level and the mandatory
/// details are there.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class ConformanceReportApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_report_is_drafted_from_a_completed_audit_with_suggested_levels()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project);
        await ResultAsync(project, audit, "1.1.1", "fail", "Logo without a text alternative");
        await ResultAsync(project, audit, "2.1.1", "pass", null);
        var path = $"/api/projects/{project}/audits/{audit}/conformance-reports";

        // Not before the audit is completed and locked.
        var early = await admin.PostAsync(path, new { edition = "wcag" });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("notCompleted", (await early.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        await LockAsync(project, audit);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(path, new { edition = "wcag", language = "fr" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(path, new { })).StatusCode);

        var created = await admin.PostAsync(path, new { edition = "international", language = "tr" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var report = (await created.Content.ReadFromJsonAsync<JsonElement>())!;
        Assert.Equal("international", report.GetProperty("edition").GetString());
        Assert.Equal("tr", report.GetProperty("language").GetString());
        Assert.Equal("Example", report.GetProperty("content").GetProperty("productName").GetString()[..7]);
        var chapters = report.GetProperty("chapters").EnumerateArray().ToList();
        Assert.Equal(16, chapters.Count);
        var a = chapters[0].GetProperty("rows").EnumerateArray().ToList();
        var first = a.Single(r => r.GetProperty("number").GetString() == "1.1.1");
        Assert.Equal("doesNotSupport", first.GetProperty("suggested").GetString());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("level").ValueKind);
        Assert.Equal("Logo without a text alternative", first.GetProperty("auditNote").GetString());
        Assert.Equal("supports", a.Single(r => r.GetProperty("number").GetString() == "2.1.1").GetProperty("suggested").GetString());
        Assert.Equal("notEvaluated", a.Single(r => r.GetProperty("number").GetString() == "1.2.1").GetProperty("suggested").GetString());
        // Chapters without an audit result suggest nothing; hardware is suggested as not applicable as a whole.
        var hardware = chapters.Single(c => c.GetProperty("id").GetString() == "hardware");
        Assert.True(hardware.GetProperty("usuallyNotApplicable").GetBoolean());
        Assert.All(hardware.GetProperty("rows").EnumerateArray(), r => Assert.Equal(JsonValueKind.Null, r.GetProperty("suggested").ValueKind));
        var missing = report.GetProperty("missing").EnumerateArray().Select(m => m.GetString()).ToList();
        Assert.Contains("levels", missing);
        Assert.Contains("contactEmail", missing);
        Assert.Contains("vendorName", missing);

        var list = await admin.Http.GetFromJsonAsync<List<JsonElement>>(path);
        Assert.Single(list!);
        Assert.Equal(report.GetProperty("undecided").GetInt32(), list![0].GetProperty("undecided").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/audits/{audit}/conformance-reports/{report.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Files_need_a_level_for_every_criterion_and_the_mandatory_details()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project);
        await ResultAsync(project, audit, "1.1.1", "fail", null);
        await LockAsync(project, audit);
        var path = $"/api/projects/{project}/audits/{audit}/conformance-reports";
        var report = (await (await admin.PostAsync(path, new { edition = "section508" })).Content.ReadFromJsonAsync<JsonElement>())!;
        var id = report.GetProperty("id").GetGuid();

        var bad = await admin.PutAsync($"{path}/{id}", new
        {
            content = new
            {
                productName = "Portal",
                contactEmail = "not an address",
                contactUrl = "javascript:alert(1)",
                entries = new[] { new { chapter = "hardware", number = "9.9.9", level = "supports" } },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var errors = (await bad.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("contactEmail", out _));
        Assert.True(errors.TryGetProperty("contactUrl", out _));
        Assert.True(errors.TryGetProperty("entries[0]", out _));

        // Without levels, no files of any kind.
        var details = new
        {
            productName = "Portal",
            productVersion = "1.0",
            reportDate = "2026-12-04",
            vendorName = "Example Corp",
            contactEmail = "access@example.com",
            evaluationMethods = "Manual audit.",
        };
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{path}/{id}", new { content = details })).StatusCode);
        var early = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "conformance", conformanceReportId = id });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        var problem = await early.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("incomplete", problem.GetProperty("code").GetString());
        Assert.Equal(["levels"], problem.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.Http.GetAsync($"{path}/{id}/openacr")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.Http.GetAsync($"{path}/{id}/document")).StatusCode);

        // A person takes the suggestions, leaves hardware out as a whole and decides the rest.
        var view = await admin.Http.GetFromJsonAsync<JsonElement>($"{path}/{id}");
        var entries = view.GetProperty("chapters").EnumerateArray()
            .Where(c => c.GetProperty("id").GetString() != "hardware")
            .SelectMany(c => c.GetProperty("rows").EnumerateArray().Select(r => new
            {
                chapter = c.GetProperty("id").GetString(),
                number = r.GetProperty("number").GetString(),
                level = r.GetProperty("suggested").ValueKind == JsonValueKind.String ? r.GetProperty("suggested").GetString() : "notApplicable",
                remarks = r.GetProperty("number").GetString() == "1.1.1" ? "  The logo has no text alternative.  " : null,
            }))
            .ToList();
        var saved = await admin.PutAsync($"{path}/{id}", new
        {
            content = new
            {
                details.productName,
                details.productVersion,
                details.reportDate,
                details.vendorName,
                details.contactEmail,
                details.evaluationMethods,
                chapters = new[] { new { chapter = "hardware", notApplicable = true, notes = "A website." } },
                entries,
            },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var complete = (await saved.Content.ReadFromJsonAsync<JsonElement>())!;
        Assert.Empty(complete.GetProperty("missing").EnumerateArray());
        Assert.True(complete.GetProperty("notEvaluated").GetInt32() > 0);
        Assert.Equal("The logo has no text alternative.", complete.GetProperty("chapters")[0].GetProperty("rows")[0].GetProperty("remarks").GetString());

        var yaml = await admin.Http.GetAsync($"{path}/{id}/openacr");
        Assert.Equal(HttpStatusCode.OK, yaml.StatusCode);
        Assert.Equal("application/yaml", yaml.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", yaml.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.StartsWith("eqlio-conformance-report-example.com-", yaml.Content.Headers.ContentDisposition!.FileName, StringComparison.Ordinal);
        var text = await yaml.Content.ReadAsStringAsync();
        Assert.Contains("This report is not complete", text, StringComparison.Ordinal);
        Assert.Contains("  hardware:\n    notes: ", text, StringComparison.Ordinal);
        Assert.Contains("    disabled: true", text, StringComparison.Ordinal);

        var docx = await admin.Http.GetAsync($"{path}/{id}/document");
        Assert.Equal(HttpStatusCode.OK, docx.StatusCode);
        using (var zip = new ZipArchive(await docx.Content.ReadAsStreamAsync()))
        {
            Assert.NotNull(zip.GetEntry("word/document.xml"));
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "conformance", conformanceReportId = id, lang = "de" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "conformance" })).StatusCode);
        var queued = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "conformance", conformanceReportId = id });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var file = await queued.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("conformance", file.GetProperty("kind").GetString());
        Assert.Equal(id, file.GetProperty("conformanceReportId").GetGuid());
        // The report's files are listed with it, not with the audit's reports.
        var files = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/reports?conformanceReportId={id}");
        Assert.Single(files.GetProperty("items").EnumerateArray());
        Assert.Empty((await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/reports")).GetProperty("items").EnumerateArray());

        // Removing the report removes its files.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/audit-reports/{file.GetProperty("id").GetGuid()}")).StatusCode);
    }

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task<Guid> AuditAsync(Guid project) =>
        (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", wcagVersion = "2.2", wcagLevel = "AA" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task ResultAsync(Guid project, Guid audit, string criterion, string outcome, string? note)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/result", new { outcome, note });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task LockAsync(Guid project, Guid audit) =>
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", new { })).StatusCode);

    private sealed record IdOnly(Guid Id);
}
