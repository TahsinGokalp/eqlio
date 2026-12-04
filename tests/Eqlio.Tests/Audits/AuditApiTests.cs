using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>Audits and their page samples through the API, on stored scans.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AuditApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task An_audit_is_created_with_the_projects_standard_changed_listed_and_deleted()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "  Spring audit ", auditor = "A. Tester" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var audit = (await created.Content.ReadFromJsonAsync<Audit>())!;
        Assert.Equal("Spring audit", audit.Name);
        Assert.Equal("2.2", audit.WcagVersion);
        Assert.Equal("AA", audit.WcagLevel);
        Assert.Equal("draft", audit.Status);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), audit.Date);
        Assert.Empty(audit.Sample.Pages);
        Assert.Null(audit.Sample.FrozenAt);

        var updated = await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}",
            new { name = "Spring audit", date = "2026-03-01", wcagVersion = "2.1", wcagLevel = "AAA", auditor = "", status = "draft" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        audit = (await updated.Content.ReadFromJsonAsync<Audit>())!;
        Assert.Equal(new DateOnly(2026, 3, 1), audit.Date);
        Assert.Equal("2.1", audit.WcagVersion);
        Assert.Equal("AAA", audit.WcagLevel);
        Assert.Null(audit.Auditor);

        var list = await admin.Http.GetFromJsonAsync<List<Summary>>($"/api/projects/{project}/audits");
        Assert.Equal(audit.Id, Assert.Single(list!).Id);

        var refused = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "", wcagVersion = "3.0", wcagLevel = "B" });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        using (var problem = JsonDocument.Parse(await refused.Content.ReadAsStringAsync()))
        {
            var errors = problem.RootElement.GetProperty("errors");
            Assert.True(errors.TryGetProperty("name", out _));
            Assert.True(errors.TryGetProperty("wcagVersion", out _));
            Assert.True(errors.TryGetProperty("wcagLevel", out _));
        }

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/audits/{audit.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_sample_is_suggested_from_the_latest_site_scan_edited_saved_and_drawn_again_with_its_seed()
    {
        var project = await ProjectAsync();
        var scan = await ScanAsync(project, ScanMode.Site,
            ("/", "Home", ScanPageStatus.Completed, null),
            ("/contact", "Contact us", ScanPageStatus.Completed, null),
            ("/login", "Sign in", ScanPageStatus.Skipped, ScanPageReason.SignInPage),
            ("/docs/guide.pdf", null, ScanPageStatus.Skipped, ScanPageReason.NotHtml),
            ("/broken", "Broken", ScanPageStatus.Failed, null),
            ("/blog/a", "A", ScanPageStatus.Completed, null),
            ("/blog/b", "B", ScanPageStatus.Completed, null),
            ("/blog/c", "C", ScanPageStatus.Completed, null),
            ("/blog/d", "D", ScanPageStatus.Completed, null),
            ("/shop/e", "E", ScanPageStatus.Completed, null));
        // A later scan of one page is not the one suggested from.
        await ScanAsync(project, ScanMode.Page, ("/", "Home", ScanPageStatus.Completed, null));
        var audit = await AuditAsync(project);

        var suggestion = await SuggestAsync(project, audit, new { randomCount = 2 });
        Assert.Equal(scan, suggestion.ScanId);
        Assert.Equal(2, suggestion.RandomCount);
        Assert.True(suggestion.Seed > 0);
        Assert.Equal("https://example.com/", suggestion.Pages.Single(p => p.PageType == "home").Url);
        Assert.Equal("https://example.com/contact", suggestion.Pages.Single(p => p.PageType == "contact").Url);
        Assert.Equal("https://example.com/login", suggestion.Pages.Single(p => p.PageType == "signIn").Url);
        Assert.Equal("https://example.com/docs/guide.pdf", suggestion.Pages.Single(p => p.PageType == "document").Url);
        Assert.DoesNotContain(suggestion.Pages, p => p.Url.EndsWith("/broken", StringComparison.Ordinal));
        Assert.Equal(2, suggestion.Pages.Count(p => p.Reason == "random"));
        Assert.Contains("search", suggestion.Missing);
        Assert.Contains("accessibilityStatement", suggestion.Missing);

        // Nothing is saved by a suggestion.
        Assert.Empty((await GetAsync(project, audit)).Sample.Pages);

        // Edited: a random page removed, a page added by hand with a note, then saved with the scan and seed.
        var pages = suggestion.Pages
            .Where(p => p != suggestion.Pages.First(x => x.Reason == "random"))
            .Select(p => new { url = p.Url, title = p.Title, pageType = p.PageType, reason = p.Reason, note = (string?)null })
            .Append(new { url = "https://example.com/search?q=test", title = (string?)"Search", pageType = "search", reason = "manual", note = (string?)"Search is not linked" })
            .ToList();
        var saved = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages, scanId = suggestion.ScanId, seed = suggestion.Seed, randomCount = 2 });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var stored = (await GetAsync(project, audit)).Sample;
        Assert.Equal(pages.Select(p => p.url), stored.Pages.Select(p => p.Url));
        Assert.Equal("Search is not linked", stored.Pages[^1].Note);
        Assert.Equal("manual", stored.Pages[^1].Reason);
        Assert.Equal(suggestion.Seed, stored.Seed);
        Assert.Equal(scan, stored.ScanId);
        Assert.Empty(stored.Changes);

        // The stored seed on the stored scan gives the same random pages, even after a newer site scan.
        await ScanAsync(project, ScanMode.Site, ("/", "Home", ScanPageStatus.Completed, null), ("/other", "Other", ScanPageStatus.Completed, null));
        var again = await SuggestAsync(project, audit, new { scanId = stored.ScanId, seed = stored.Seed, randomCount = 2 });
        Assert.Equal(
            suggestion.Pages.Where(p => p.Reason == "random").Select(p => p.Url),
            again.Pages.Where(p => p.Reason == "random").Select(p => p.Url));
        Assert.Equal(suggestion.Pages.Select(p => p.Url), again.Pages.Select(p => p.Url));
    }

    [Fact]
    public async Task Changes_to_a_frozen_sample_are_recorded_and_starting_the_audit_freezes_it()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project);
        await SaveAsync(project, audit, ("https://example.com/", "home", "manual"), ("https://example.com/a", "other", "manual"));
        Assert.Empty((await GetAsync(project, audit)).Sample.Changes);

        // Starting the audit freezes the sample.
        var started = await admin.PutAsync($"/api/projects/{project}/audits/{audit}", new { name = "Audit", status = "inProgress" });
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var frozen = (await GetAsync(project, audit)).Sample;
        Assert.NotNull(frozen.FrozenAt);
        Assert.Equal(EqlioApp.AdminEmail, frozen.FrozenBy);

        await SaveAsync(project, audit, ("https://example.com/", "home", "manual"), ("https://example.com/a", "form", "manual"), ("https://example.com/b", "other", "manual"));
        await SaveAsync(project, audit, ("https://example.com/", "home", "manual"), ("https://example.com/b", "other", "manual"));
        var changes = (await GetAsync(project, audit)).Sample.Changes;
        // Newest first; within one save, in the order of the sample.
        Assert.Equal(["removed", "added", "changed"], changes.Select(c => c.Kind));
        Assert.Equal(["https://example.com/a", "https://example.com/b", "https://example.com/a"], changes.Select(c => c.Url));
        Assert.Equal("form", changes[2].PageType);
        Assert.All(changes, c => Assert.Equal(EqlioApp.AdminEmail, c.User));

        // Freezing again changes nothing.
        var again = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/sample/freeze", null);
        Assert.Equal(frozen.FrozenAt, (await again.Content.ReadFromJsonAsync<Audit>())!.Sample.FrozenAt);
    }

    [Fact]
    public async Task A_draft_sample_can_be_frozen_by_hand_and_wrong_samples_are_refused()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project);

        var frozen = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/sample/freeze", null);
        var body = (await frozen.Content.ReadFromJsonAsync<Audit>())!;
        Assert.Equal("draft", body.Status);
        Assert.NotNull(body.Sample.FrozenAt);

        var refused = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample", new
        {
            pages = new object[]
            {
                new { url = "ftp://example.com/", pageType = "home", reason = "manual" },
                new { url = "https://example.com/x", pageType = "home", reason = "manual" },
                new { url = "https://example.com/x", pageType = "home", reason = "manual" },
                new { url = "https://example.com/y", reason = "manual" },
            },
            randomCount = 99,
        });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        using var problem = JsonDocument.Parse(await refused.Content.ReadAsStringAsync());
        var errors = problem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("pages[0].url", out _));
        Assert.True(errors.TryGetProperty("pages[2].url", out _));
        Assert.True(errors.TryGetProperty("pages[3].pageType", out _));
        Assert.True(errors.TryGetProperty("randomCount", out _));

        var otherScan = await ScanAsync(await ProjectAsync(), ScanMode.Site, ("/", "Home", ScanPageStatus.Completed, null));
        var wrongScan = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/sample/suggestion", new { scanId = otherScan });
        Assert.Equal(HttpStatusCode.BadRequest, wrongScan.StatusCode);

        // Without a scan the suggestion is empty and every key type is missing.
        var empty = await SuggestAsync(project, audit, new { });
        Assert.Null(empty.ScanId);
        Assert.Empty(empty.Pages);
        Assert.Contains("home", empty.Missing);
    }

    private async Task<Guid> ProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    private async Task<Guid> AuditAsync(Guid project)
    {
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit" });
        return (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    private async Task<Audit> GetAsync(Guid project, Guid audit) =>
        (await admin.Http.GetFromJsonAsync<Audit>($"/api/projects/{project}/audits/{audit}"))!;

    private async Task<Suggestion> SuggestAsync(Guid project, Guid audit, object body)
    {
        var response = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/sample/suggestion", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Suggestion>())!;
    }

    private async Task SaveAsync(Guid project, Guid audit, params (string Url, string Type, string Reason)[] pages)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages = pages.Select(p => new { url = p.Url, pageType = p.Type, reason = p.Reason }) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>A finished scan with pages at these paths, stored as a worker would.</summary>
    private async Task<Guid> ScanAsync(Guid project, ScanMode mode, params (string Path, string? Title, ScanPageStatus Status, ScanPageReason? Reason)[] pages)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project,
            Url = "https://example.com/",
            Mode = mode,
            Status = ScanStatus.Completed,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now,
        };
        db.Scans.Add(scan);
        db.ScanPages.AddRange(pages.Select((page, i) => new ScanPage
        {
            ScanId = scan.Id,
            Url = "https://example.com" + page.Path,
            Title = page.Title,
            Depth = page.Path == "/" ? 0 : 1,
            Sequence = i,
            Status = page.Status,
            Reason = page.Reason,
            Viewports = page.Status == ScanPageStatus.Completed ? ["desktop"] : [],
        }));
        await db.SaveChangesAsync();
        return scan.Id;
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Page(string Url, string? Title, string PageType, string Reason, string? Note);

    private sealed record Change(string Kind, string Url, string PageType, string Reason, string? User, DateTimeOffset ChangedAt);

    private sealed record Sample(Guid? ScanId, int? Seed, int? RandomCount, DateTimeOffset? FrozenAt, string? FrozenBy, List<Page> Pages, List<Change> Changes);

    private sealed record Audit(Guid Id, string Name, DateOnly Date, string WcagVersion, string WcagLevel, string? Auditor, string Status, Sample Sample);

    private sealed record Summary(Guid Id, string Name, int PageCount);

    private sealed record Suggestion(Guid? ScanId, int Seed, int RandomCount, List<Page> Pages, List<string> Missing);
}
