using System.Net;
using System.Net.Http.Json;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Audits;

/// <summary>
/// An audit against the Turkish Level A checklist through the API: starting it, answering its questions with the
/// branching, the commission, the tests of the three stages, locking and asking for its review report.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class TurkeyReviewApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task An_audit_against_the_checklist_uses_wcag_22_level_a_and_the_current_list()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "İnceleme", standard = "turkeyLevelA", platform = "mobile", institution = "Örnek Üniversitesi" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var audit = (await created.Content.ReadFromJsonAsync<AuditOnly>())!;
        Assert.Equal(("turkeyLevelA", "V2.2.30.01", "mobile", "Örnek Üniversitesi"), (audit.Standard, audit.ChecklistVersion, audit.Platform, audit.Institution));
        Assert.Equal(("2.2", "A"), (audit.WcagVersion, audit.WcagLevel));

        var review = await ReviewAsync(project, audit.Id);
        Assert.Equal(31, review.Criteria.Count);
        Assert.Equal(126, review.Criteria.Sum(c => c.Questions.Count));
        Assert.StartsWith("Mobil uygulamada ", review.Criteria[0].Questions[0].Text, StringComparison.Ordinal);
        Assert.Equal(("1.1.1", "Metin Dışı İçerik"), (review.Criteria[0].Wcag, review.Criteria[0].Name));
        Assert.Equal("https://www.aile.gov.tr/media/325317/kontrol_listesi_a_seviyesi_web_siteleri_ve_mobil_uygulamalar.pdf", review.Source.SourceUrl);
        Assert.Equal(["tooFewMembers", "noWebMobileUnit"], review.Checks.CommissionWarnings);
        Assert.Equal(["visual", "hearing", "physical"], review.Checks.MissingGroups);

        // The standard is fixed once the audit is started, and the list asks for Level A of 2.2 only.
        var change = await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}", new { name = "İnceleme", standard = "wcag" });
        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
        var wrongLevel = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "x", standard = "turkeyLevelA", wcagLevel = "AA" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongLevel.StatusCode);

        // Leaving the platform out of a change keeps it.
        var renamed = await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}", new { name = "Yeni ad", institution = "Örnek Üniversitesi" });
        Assert.Equal("mobile", (await renamed.Content.ReadFromJsonAsync<AuditOnly>())!.Platform);

        // A WCAG audit has no checklist review.
        var wcag = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "WCAG" })).Content.ReadFromJsonAsync<AuditOnly>())!;
        Assert.Equal("wcag", wcag.Standard);
        Assert.Null(wcag.ChecklistVersion);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{wcag.Id}/review")).StatusCode);
    }

    [Fact]
    public async Task Answers_branch_and_a_skipped_answer_is_kept()
    {
        var (project, audit) = await AuditAsync();
        Assert.Equal(HttpStatusCode.OK, (await AnswerAsync(project, audit, 3, "no", null, "https://example.com/ #logo")).StatusCode);
        var review = await ReviewAsync(project, audit);
        var third = Question(review, 3);
        Assert.Equal(("no", "notMet", "https://example.com/ #logo"), (third.Answer, third.Result, third.Evidence));
        Assert.Equal("notMet", review.Criteria[0].Status);

        // No non-text content: questions 2 to 16 are skipped; the answer to 3 stays but no longer counts.
        await AnswerAsync(project, audit, 1, "no", null, null);
        review = await ReviewAsync(project, audit);
        third = Question(review, 3);
        Assert.Equal(("no", "skipped"), (third.Answer, third.Result));
        Assert.Equal("notApplicable", review.Criteria[0].Status);

        await AnswerAsync(project, audit, 1, "yes", null, null);
        Assert.Equal("notMet", Question(await ReviewAsync(project, audit), 3).Result);

        // An unwanted situation: yes means it is not met.
        await AnswerAsync(project, audit, 105, "yes", null, null);
        await AnswerAsync(project, audit, 106, "yes", "Odak menüyü açıyor", null);
        Assert.Equal("notMet", (await ReviewAsync(project, audit)).Criteria[24].Status);

        // Not applicable needs a reason; on a precondition it records an exception and skips.
        var noReason = await AnswerAsync(project, audit, 73, "notApplicable", " ", null);
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        await AnswerAsync(project, audit, 73, "notApplicable", "Süre sınırı 20 saatten uzun", null);
        review = await ReviewAsync(project, audit);
        Assert.Equal("notApplicable", Question(review, 73).Result);
        Assert.Equal("skipped", Question(review, 74).Result);

        // Clearing everything removes the answer.
        await AnswerAsync(project, audit, 3, null, null, null);
        Assert.Null(Question(await ReviewAsync(project, audit), 3).Answer);

        Assert.Equal(HttpStatusCode.NotFound, (await AnswerAsync(project, audit, 127, "yes", null, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AnswerAsync(project, audit, 1, "maybe", null, null)).StatusCode);
    }

    [Fact]
    public async Task The_commission_and_the_three_stages_are_recorded()
    {
        var (project, audit) = await AuditAsync();
        var members = new[]
        {
            new { name = "Ayşe Yılmaz", title = "Bilgi İşlem Daire Başkanı", unit = "Bilgi İşlem", webMobileUnit = true },
            new { name = "Çağrı Öz", title = "Uzman", unit = "Engelli Birimi", webMobileUnit = false },
            new { name = "İpek Güneş", title = (string)null!, unit = (string)null!, webMobileUnit = false },
        };
        var saved = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/review/commission", new { members });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var review = (await saved.Content.ReadFromJsonAsync<Review>())!;
        Assert.Equal(["Ayşe Yılmaz", "Çağrı Öz", "İpek Güneş"], review.Commission.Select(m => m.Name));
        Assert.Empty(review.Checks.CommissionWarnings);
        var unnamed = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/review/commission", new { members = new[] { new { name = " " } } });
        Assert.Equal(HttpStatusCode.BadRequest, unnamed.StatusCode);

        // A user test names the disability group; other stages do not.
        var noGroup = await TestAsync(project, audit, new { stage = "user", date = "2026-12-01", performedBy = "Katılımcı 1" });
        Assert.Equal(HttpStatusCode.BadRequest, noGroup.StatusCode);
        var groupOnManual = await TestAsync(project, audit, new { stage = "manual", date = "2026-12-01", performedBy = "Ayşe", disabilityGroup = "visual" });
        Assert.Equal(HttpStatusCode.BadRequest, groupOnManual.StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await TestAsync(project, audit, new { stage = "automated", date = "2026-12-01", performedBy = "Ayşe", tools = "Eqlio" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await TestAsync(project, audit, new { stage = "manual", date = "2026-12-02", performedBy = "Çağrı", tools = "Klavye, NVDA" })).StatusCode);
        var user = await TestAsync(project, audit, new
        {
            stage = "user", date = "2026-12-03", performedBy = "Katılımcı 1", disabilityGroup = "visual",
            assistiveTechnology = "NVDA 2025.3", result = "Başvuru formu tamamlandı; hata iletileri okunmadı.",
        });
        Assert.Equal(HttpStatusCode.Created, user.StatusCode);
        review = (await user.Content.ReadFromJsonAsync<Review>())!;
        Assert.Equal(3, review.Tests.Count);
        Assert.Empty(review.Checks.MissingStages);
        Assert.Equal(["hearing", "physical"], review.Checks.MissingGroups);

        var userTest = review.Tests.Single(t => t.Stage == "user");
        Assert.Equal(("visual", "NVDA 2025.3"), (userTest.DisabilityGroup, userTest.AssistiveTechnology));
        var changed = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/review/tests/{userTest.Id}",
            new { stage = "user", date = "2026-12-03", performedBy = "Katılımcı 1", disabilityGroup = "hearing" });
        Assert.Equal(["visual", "physical"], (await changed.Content.ReadFromJsonAsync<Review>())!.Checks.MissingGroups);
        Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}/review/tests/{userTest.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}/review/tests/{userTest.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_locked_audit_cannot_change_and_its_review_report_is_in_turkish()
    {
        var (project, audit) = await AuditAsync();
        await AnswerAsync(project, audit, 1, "no", null, null);

        // The review report: only for the checklist, only in Turkish.
        var english = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "review", lang = "en" });
        Assert.Equal(HttpStatusCode.BadRequest, english.StatusCode);
        var queued = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { kind = "review" });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var report = (await queued.Content.ReadFromJsonAsync<ReportOnly>())!;
        Assert.Equal(("review", "tr"), (report.Kind, report.Language));
        // A results report alongside it is a separate report.
        var results = (await (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "tr" })).Content.ReadFromJsonAsync<ReportOnly>())!;
        Assert.NotEqual(report.Id, results.Id);
        Assert.Equal("results", results.Kind);

        var wcag = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "WCAG" })).Content.ReadFromJsonAsync<AuditOnly>())!;
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{wcag.Id}/reports", new { kind = "review" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AnswerAsync(project, audit, 1, "yes", null, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync($"/api/projects/{project}/audits/{audit}/review/commission", new { members = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await TestAsync(project, audit, new { stage = "manual", date = "2026-12-01", performedBy = "x" })).StatusCode);
        Assert.Equal("answered", Question(await ReviewAsync(project, audit), 1).Result);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/projects/{project}/audits/{audit}/review")).StatusCode);
    }

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects", new { name = $"Örnek {Guid.NewGuid():N}", baseUrl = "https://example.com/" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task<(Guid Project, Guid Audit)> AuditAsync()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "İnceleme", standard = "turkeyLevelA" });
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private async Task<Review> ReviewAsync(Guid project, Guid audit) =>
        (await admin.Http.GetFromJsonAsync<Review>($"/api/projects/{project}/audits/{audit}/review"))!;

    private Task<HttpResponseMessage> AnswerAsync(Guid project, Guid audit, int number, string? answer, string? note, string? evidence) =>
        admin.PutAsync($"/api/projects/{project}/audits/{audit}/review/questions/{number}", new { answer, note, evidence });

    private Task<HttpResponseMessage> TestAsync(Guid project, Guid audit, object body) =>
        admin.PostAsync($"/api/projects/{project}/audits/{audit}/review/tests", body);

    private static ReviewQuestion Question(Review review, int number) =>
        review.Criteria.SelectMany(c => c.Questions).Single(q => q.Number == number);

    private sealed record IdOnly(Guid Id);

    private sealed record AuditOnly(
        Guid Id, string WcagVersion, string WcagLevel, string Standard, string? ChecklistVersion, string Platform, string? Institution);

    private sealed record ReportOnly(Guid Id, string Kind, string Language);

    private sealed record ReviewQuestion(int Number, string Kind, string Text, string? Answer, string Result, string? Note, string? Evidence);

    private sealed record ReviewCriterion(int Number, string Wcag, string Name, string Status, List<ReviewQuestion> Questions);

    private sealed record Member(string Name, string? Title, string? Unit, bool WebMobileUnit);

    private sealed record Test(long Id, string Stage, string? DisabilityGroup, string? AssistiveTechnology);

    private sealed record Checks(List<string> CommissionWarnings, List<string> MissingGroups, List<string> MissingStages);

    private sealed record Source(string Version, string SourceUrl);

    private sealed record Review(Source Source, List<ReviewCriterion> Criteria, List<Member> Commission, List<Test> Tests, Checks Checks);
}
