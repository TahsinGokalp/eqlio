using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>Guided tests through the API: answers kept step by step, the scanned page's contents and results recorded in the checklist.</summary>
[Collection(PostgresCollection.Name)]
public sealed class GuidedTestApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Home = "https://example.com/";
    private const string Contact = "https://example.com/contact";

    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Every_test_can_be_done_from_start_to_end_and_its_answers_reach_the_right_criteria()
    {
        var (project, audit) = await AuditAsync("AA");
        await SampleAsync(project, audit, Home);

        foreach (var test in GuidedTestCatalog.Current.Tests)
        {
            var state = await GetAsync(project, audit, test.Id, Home);
            Assert.Equal(test.Steps[0].Id, state.NextStep);
            foreach (var step in test.Steps)
            {
                state = await AnswerAsync(project, audit, test.Id, Home, step.Id, "yes");
            }

            Assert.True(state.Complete);
            Assert.Null(state.NextStep);
            Assert.Equal(test.Steps.Count, state.Answered);

            var applied = await ApplyAsync(project, audit, test.Id, Home);
            var passed = test.Steps.SelectMany(s => s.FullCriteria).Distinct().Order().ToList();
            Assert.Equal(passed, applied.Applied.Select(a => a.Criterion).Order().ToList());
            Assert.All(applied.Applied, a => Assert.Equal("pass", a.Outcome));
            Assert.All(applied.Test.Criteria.Where(c => passed.Contains(c.Number)), c => Assert.Equal("pass", c.Checklist));

            // Criteria only partly checked by any test are left to the checklist.
            var whole = GuidedTestCatalog.Current.Tests.SelectMany(t => t.Steps).SelectMany(s => s.FullCriteria);
            foreach (var partial in test.Steps.SelectMany(s => s.PartialCriteria).Except(whole))
            {
                Assert.Equal("notChecked", applied.Test.Criteria.Single(c => c.Number == partial).Checklist);
            }
        }

        var criterion = await admin.Http.GetFromJsonAsync<CriterionResult>($"/api/projects/{project}/audits/{audit}/criteria/2.1.2");
        Assert.Equal("pass", criterion!.Outcome);
        Assert.Equal("pass", Assert.Single(criterion.Pages).Result.Outcome);
        Assert.Equal(EqlioApp.AdminEmail, Assert.Single(criterion.History).User);

        var overview = await admin.Http.GetFromJsonAsync<Overview>($"/api/projects/{project}/audits/{audit}/guided/");
        Assert.Equal(5, overview!.Tests.Count);
        Assert.Equal(5, overview.Progress.Count(p => p.PageUrl == Home && p.Complete));
    }

    [Fact]
    public async Task A_failed_step_fails_its_criteria_on_the_page_and_answers_can_be_resumed()
    {
        var (project, audit) = await AuditAsync("A");
        await SampleAsync(project, audit, Home, Contact);

        await AnswerAsync(project, audit, "keyboard", Contact, "skipLink", "yes");
        var state = await AnswerAsync(project, audit, "keyboard", Contact, "reach", "no", "The menu cannot be opened");
        Assert.Equal("trap", state.NextStep);
        Assert.Equal(2, state.Answered);

        // Resuming later starts where it stopped, with the notes kept.
        state = await GetAsync(project, audit, "keyboard", Contact);
        Assert.Equal("trap", state.NextStep);
        Assert.Equal("The menu cannot be opened", state.Steps.Single(s => s.Id == "reach").Note);
        Assert.Equal("fail", state.Criteria.Single(c => c.Number == "2.1.1").Outcome);

        // 2.4.7 is Level AA: shown, but not part of a Level A audit.
        Assert.False(state.Criteria.Single(c => c.Number == "2.4.7").InAudit);

        foreach (var step in new[] { "trap", "order", "visible", "obscured", "onFocus", "shortcuts" })
        {
            await AnswerAsync(project, audit, "keyboard", Contact, step, "yes");
        }

        var applied = await ApplyAsync(project, audit, "keyboard", Contact);
        Assert.Contains(applied.Applied, a => a is { Criterion: "2.1.1", Outcome: "fail" });
        Assert.DoesNotContain(applied.Applied, a => a.Criterion is "2.4.7" or "2.4.11");

        var criterion = await admin.Http.GetFromJsonAsync<CriterionResult>($"/api/projects/{project}/audits/{audit}/criteria/2.1.1");
        Assert.Equal("fail", criterion!.Outcome);
        Assert.Equal("fail", criterion.Pages.Single(p => p.Url == Contact).Result.Outcome);
        Assert.Equal("notChecked", criterion.Pages.Single(p => p.Url == Home).Result.Outcome);

        // Recording again changes nothing; a failure in another test on the page wins over a pass.
        Assert.Empty((await ApplyAsync(project, audit, "keyboard", Contact)).Applied);
        await AnswerAsync(project, audit, "media", Contact, "autoplay", "yes");
        state = await AnswerAsync(project, audit, "media", Contact, "hasMedia", "yes");
        state = await AnswerAsync(project, audit, "media", Contact, "controls", "no");
        Assert.Equal("fail", state.Criteria.Single(c => c.Number == "2.1.1").Combined);

        // An answer is removed by answering nothing.
        state = await AnswerAsync(project, audit, "media", Contact, "controls", null);
        Assert.Equal("notChecked", state.Criteria.Single(c => c.Number == "4.1.2").Outcome);
    }

    [Fact]
    public async Task Image_and_heading_tests_list_the_scanned_page_and_judge_each_item()
    {
        var (project, audit) = await AuditAsync("AA");
        await SampleAsync(project, audit, Home);
        await ScanWithInventoryAsync(project);

        var state = await GetAsync(project, audit, "images", Home);
        Assert.NotNull(state.Inventory);
        Assert.Equal(Home, state.Inventory!.Url);
        Assert.Equal(["Logo", ""], state.Inventory.Data.Images.Select(i => i.Alt).ToList());
        Assert.Equal(["Welcome", "News"], state.Inventory.Data.Headings.Select(h => h.Text).ToList());

        await AnswerAsync(project, audit, "images", Home, "hasImages", "yes");
        state = await AnswerAsync(project, audit, "images", Home, "alt", "yes", item: "#logo");
        Assert.Equal("open", state.Steps.Single(s => s.Id == "alt").Status);
        state = await AnswerAsync(project, audit, "images", Home, "alt", "no", "This photo shows a product", item: "img.photo");
        Assert.Equal("no", state.Steps.Single(s => s.Id == "alt").Status);
        Assert.Equal(2, state.Steps.Single(s => s.Id == "alt").Items.Count);
        Assert.Equal("fail", state.Criteria.Single(c => c.Number == "1.1.1").Outcome);

        await AnswerAsync(project, audit, "headings", Home, "describe", "yes", item: "h1");
        state = await AnswerAsync(project, audit, "headings", Home, "describe", "yes", item: "h2");
        Assert.Equal("yes", state.Steps.Single(s => s.Id == "describe").Status);

        var applied = await ApplyAsync(project, audit, "images", Home);
        Assert.Contains(applied.Applied, a => a is { Criterion: "1.1.1", Outcome: "fail" });
    }

    [Fact]
    public async Task Tests_for_the_whole_site_record_the_result_of_the_whole_criterion()
    {
        var (project, audit) = await AuditAsync("AA");
        var state = await AnswerAsync(project, audit, "headings", null, "title", "yes");
        Assert.Equal(string.Empty, state.PageUrl);
        Assert.Null(state.Inventory);
        await ApplyAsync(project, audit, "headings", null);
        var criterion = await admin.Http.GetFromJsonAsync<CriterionResult>($"/api/projects/{project}/audits/{audit}/criteria/2.4.2");
        Assert.Equal("pass", criterion!.Outcome);
    }

    [Fact]
    public async Task Wrong_answers_are_refused_and_a_locked_audit_cannot_change()
    {
        var (project, audit) = await AuditAsync("AA");
        await SampleAsync(project, audit, Home);
        var path = $"/api/projects/{project}/audits/{audit}/guided";

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{path}/colours")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"{path}/keyboard?page=https://example.com/elsewhere")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"{path}/keyboard/answers", new { step = "nothing", answer = "yes" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"{path}/forms/answers", new { step = "hasForm", answer = "notApplicable" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"{path}/keyboard/answers", new { step = "reach", item = "a", answer = "yes" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"{path}/keyboard/answers", new { step = "reach", answer = "maybe" })).StatusCode);

        await AnswerAsync(project, audit, "keyboard", Home, "reach", "yes");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/lock", null)).StatusCode);

        var locked = await admin.PutAsync($"{path}/keyboard/answers", new { pageUrl = Home, step = "trap", answer = "yes" });
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{path}/keyboard/apply", new { pageUrl = Home })).StatusCode);

        // Still readable.
        var state = await GetAsync(project, audit, "keyboard", Home);
        Assert.NotNull(state.LockedAt);
        Assert.Equal("yes", state.Steps.Single(s => s.Id == "reach").Answer);
    }

    private async Task<(Guid Project, Guid Audit)> AuditAsync(string level)
    {
        var project = (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = Home })).Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", wcagVersion = "2.2", wcagLevel = level });
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private async Task SampleAsync(Guid project, Guid audit, params string[] urls)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages = urls.Select(url => new { url, pageType = "other", reason = "manual" }) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<TestState> GetAsync(Guid project, Guid audit, string test, string page) =>
        (await admin.Http.GetFromJsonAsync<TestState>(
            $"/api/projects/{project}/audits/{audit}/guided/{test}?page={Uri.EscapeDataString(page)}"))!;

    private async Task<TestState> AnswerAsync(
        Guid project, Guid audit, string test, string? pageUrl, string step, string? answer, string? note = null, string? item = null)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/guided/{test}/answers", new { pageUrl, step, item, answer, note });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TestState>())!;
    }

    private async Task<ApplyResult> ApplyAsync(Guid project, Guid audit, string test, string? pageUrl)
    {
        var response = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/guided/{test}/apply", new { pageUrl });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ApplyResult>())!;
    }

    /// <summary>A finished scan of the home page with two images and two headings.</summary>
    private async Task ScanWithInventoryAsync(Guid project)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project,
            Url = Home,
            Mode = ScanMode.Site,
            Status = ScanStatus.Completed,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now,
        };
        db.Scans.Add(scan);
        var page = new ScanPage { ScanId = scan.Id, Url = Home, Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();
        db.ScanPageInventories.Add(new ScanPageInventory
        {
            PageId = page.Id,
            Data = new PageInventory
            {
                Language = "en",
                Title = "Home",
                Images =
                [
                    new InventoryImage("#logo", "img", "https://example.com/logo.png", "Logo", "Logo", false, true, "Logo"),
                    new InventoryImage("img.photo", "img", "https://example.com/photo.jpg", "", null, true, false, null),
                ],
                Headings = [new InventoryHeading("h1", 1, "Welcome"), new InventoryHeading("h2", 2, "News")],
            },
        });
        await db.SaveChangesAsync();
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Result(string Outcome);

    private sealed record PageResult(string Url, Result Result);

    private sealed record Change(string? User);

    private sealed record CriterionResult(string Outcome, List<PageResult> Pages, List<Change> History);

    private sealed record ItemAnswer(string Item, string Answer);

    private sealed record Step(string Id, string Status, string? Answer, string? Note, List<ItemAnswer> Items);

    private sealed record Criterion(string Number, bool InAudit, string Outcome, string Combined, string Checklist);

    private sealed record Image(string Selector, string? Alt);

    private sealed record Heading(int Level, string Text);

    private sealed record InventoryData(List<Image> Images, List<Heading> Headings);

    private sealed record Inventory(string Url, InventoryData Data);

    private sealed record TestState(
        string PageUrl, DateTimeOffset? LockedAt, int Answered, string? NextStep, bool Complete, List<Step> Steps, List<Criterion> Criteria, Inventory? Inventory);

    private sealed record Applied(string Criterion, string Outcome);

    private sealed record ApplyResult(List<Applied> Applied, TestState Test);

    private sealed record TestInfo(string Id);

    private sealed record Progress(string PageUrl, string Test, bool Complete);

    private sealed record Overview(List<TestInfo> Tests, List<Progress> Progress);
}
