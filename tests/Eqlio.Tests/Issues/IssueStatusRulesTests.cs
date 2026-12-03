using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Tests.Issues;

/// <summary>How scans and people change an issue's status.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueStatusRulesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioDbContext db = null!;
    private Guid projectId;

    public async Task InitializeAsync()
    {
        db = new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options);
        await db.Database.MigrateAsync();
        var project = new Project { Id = Guid.CreateVersion7(), Name = "Example", BaseUrl = "https://example.com/", DefaultLanguage = "en", CreatedAt = DateTimeOffset.UtcNow };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        projectId = project.Id;
    }

    public async Task DisposeAsync() => await db.DisposeAsync();

    [Fact]
    public async Task An_open_issue_a_completed_scan_no_longer_finds_on_its_pages_is_fixed()
    {
        var first = await ScanAsync(("/a", ["desktop"]), ("/b", ["desktop"]));
        var issue = await IssueAsync(first, "/a", "/b");
        var second = await ScanAsync(("/a", ["desktop"]), ("/b", ["desktop"]), ("/c", ["desktop"]));

        Assert.Equal(1, await IssueStatusRules.FixMissingAsync(db, second));

        var stored = await ReloadAsync(issue);
        Assert.Equal(IssueStatus.Fixed, stored.Status);
        Assert.NotNull(stored.StatusChangedAt);
        var change = Assert.Single(await db.IssueStatusChanges.Where(c => c.IssueId == issue).ToListAsync());
        Assert.Equal((IssueStatus.Open, IssueStatus.Fixed, IssueStatusCause.NotFound), (change.FromStatus, change.ToStatus, change.Cause));
        Assert.Equal(second, change.ScanId);
        Assert.Null(change.UserId);

        // Running the rule again changes nothing.
        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, second));
    }

    [Fact]
    public async Task An_issue_stays_open_while_a_page_it_was_on_was_not_checked()
    {
        var first = await ScanAsync(("/a", ["desktop"]), ("/b", ["desktop"]));
        var issue = await IssueAsync(first, "/a", "/b");

        // Only one of its pages scanned again.
        var onePage = await ScanAsync(("/a", ["desktop"]));
        // Its page scanned, but it failed to load.
        var failed = await ScanAsync(("/a", ["desktop"]), ("/b", ["desktop"]));
        await db.ScanPages.Where(p => p.ScanId == failed && p.Url.EndsWith("/b")).ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ScanPageStatus.Failed));

        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, onePage));
        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, failed));
        Assert.Equal(IssueStatus.Open, (await ReloadAsync(issue)).Status);
    }

    [Fact]
    public async Task An_issue_found_on_a_phone_stays_open_when_its_page_was_checked_only_on_a_desktop()
    {
        var first = await ScanAsync(("/a", ["desktop", "mobile"]));
        var issue = await IssueAsync(first, ["mobile"], "/a");
        var desktopOnly = await ScanAsync(("/a", ["desktop"]));
        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, desktopOnly));

        var both = await ScanAsync(("/a", ["desktop", "mobile"]));
        Assert.Equal(1, await IssueStatusRules.FixMissingAsync(db, both));
        Assert.Equal(IssueStatus.Fixed, (await ReloadAsync(issue)).Status);
    }

    [Fact]
    public async Task Only_a_completed_scan_fixes_issues()
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");

        foreach (var status in new[] { ScanStatus.Cancelled, ScanStatus.Interrupted, ScanStatus.Running })
        {
            var scan = await ScanAsync(status, ("/a", ["desktop"]));
            Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, scan));
        }

        Assert.Equal(IssueStatus.Open, (await ReloadAsync(issue)).Status);
    }

    [Fact]
    public async Task An_issue_another_scan_found_after_this_one_started_stays_open()
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");
        var slow = await ScanAsync(("/a", ["desktop"]));
        await db.Scans.Where(s => s.Id == slow).ExecuteUpdateAsync(set => set.SetProperty(s => s.StartedAt, DateTimeOffset.UtcNow.AddMinutes(-10)));

        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, slow));
        Assert.Equal(IssueStatus.Open, (await ReloadAsync(issue)).Status);
    }

    [Theory]
    [InlineData(IssueStatus.Ignored)]
    [InlineData(IssueStatus.FalsePositive)]
    public async Task Ignored_issues_and_false_positives_are_kept_by_later_scans(IssueStatus status)
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");
        await IssueStatusRules.SetAsync(db, [issue], status, "Checked by hand", userId: null);

        // Not found any more: not fixed.
        var missing = await ScanAsync(("/a", ["desktop"]));
        Assert.Equal(0, await IssueStatusRules.FixMissingAsync(db, missing));

        // Found again: not reopened.
        var again = await ScanAsync(("/a", ["desktop"]));
        await IssueAsync(again, "/a");
        Assert.Equal(0, await IssueStatusRules.ReopenFoundAsync(db, again, [issue]));

        var stored = await ReloadAsync(issue);
        Assert.Equal(status, stored.Status);
        Assert.Equal("Checked by hand", stored.Note);
        Assert.Single(await db.IssueStatusChanges.Where(c => c.IssueId == issue).ToListAsync());
    }

    [Fact]
    public async Task A_fixed_issue_found_again_is_open_again_and_says_so()
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");
        var missing = await ScanAsync(("/a", ["desktop"]));
        await IssueStatusRules.FixMissingAsync(db, missing);

        var again = await ScanAsync(("/a", ["desktop"]));
        await IssueAsync(again, "/a");
        Assert.Equal(1, await IssueStatusRules.ReopenFoundAsync(db, again, [issue]));

        var stored = await ReloadAsync(issue);
        Assert.Equal(IssueStatus.Open, stored.Status);
        Assert.NotNull(stored.ReopenedAt);
        var changes = await db.IssueStatusChanges.Where(c => c.IssueId == issue).OrderBy(c => c.Id).ToListAsync();
        Assert.Equal([IssueStatusCause.NotFound, IssueStatusCause.FoundAgain], changes.Select(c => c.Cause));
        Assert.Equal((IssueStatus.Fixed, IssueStatus.Open, again), (changes[1].FromStatus, changes[1].ToStatus, changes[1].ScanId));

        // An open issue found again is left alone.
        Assert.Equal(0, await IssueStatusRules.ReopenFoundAsync(db, again, [issue]));

        // Fixed again, the reopened mark goes.
        var fixedAgain = await ScanAsync(("/a", ["desktop"]));
        Assert.Equal(1, await IssueStatusRules.FixMissingAsync(db, fixedAgain));
        Assert.Null((await ReloadAsync(issue)).ReopenedAt);
    }

    [Fact]
    public async Task A_person_changes_the_status_and_the_note_and_each_change_is_recorded()
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");
        var other = await IssueAsync(first, "other", ["desktop"], "/a");
        var userId = await UserAsync();

        Assert.Equal([issue], await IssueStatusRules.SetAsync(db, [issue], IssueStatus.FalsePositive, "  Decorative image  ", userId));
        // Same state: nothing recorded.
        Assert.Empty(await IssueStatusRules.SetAsync(db, [issue], IssueStatus.FalsePositive, "Decorative image", userId));
        // Note only, then removing it.
        Assert.Equal([issue], await IssueStatusRules.SetAsync(db, [issue], null, "Has alt text in the CMS", userId));
        Assert.Equal([issue], await IssueStatusRules.SetAsync(db, [issue], null, "", userId));
        // Several at once: only the one not already ignored changes.
        await IssueStatusRules.SetAsync(db, [other], IssueStatus.Ignored, null, userId);
        Assert.Equal([issue], await IssueStatusRules.SetAsync(db, [issue, other], IssueStatus.Ignored, null, userId));

        var stored = await ReloadAsync(issue);
        Assert.Equal(IssueStatus.Ignored, stored.Status);
        Assert.Null(stored.Note);
        var changes = await db.IssueStatusChanges.Where(c => c.IssueId == issue).OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(4, changes.Count);
        Assert.All(changes, c => Assert.Equal((IssueStatusCause.Manual, userId, (Guid?)null), (c.Cause, c.UserId, c.ScanId)));
        Assert.Equal((IssueStatus.Open, IssueStatus.FalsePositive, true, "Decorative image"), (changes[0].FromStatus, changes[0].ToStatus, changes[0].NoteChanged, changes[0].Note));
        Assert.Equal((IssueStatus.FalsePositive, IssueStatus.FalsePositive, true, "Has alt text in the CMS"), (changes[1].FromStatus, changes[1].ToStatus, changes[1].NoteChanged, changes[1].Note));
        Assert.Equal((true, (string?)null), (changes[2].NoteChanged, changes[2].Note));
        Assert.Equal((IssueStatus.FalsePositive, IssueStatus.Ignored, false), (changes[3].FromStatus, changes[3].ToStatus, changes[3].NoteChanged));
    }

    [Fact]
    public async Task Changing_the_status_by_hand_clears_the_reopened_mark()
    {
        var first = await ScanAsync(("/a", ["desktop"]));
        var issue = await IssueAsync(first, "/a");
        await IssueStatusRules.SetAsync(db, [issue], IssueStatus.Fixed, null, userId: null);
        var again = await ScanAsync(("/a", ["desktop"]));
        await IssueAsync(again, "/a");
        await IssueStatusRules.ReopenFoundAsync(db, again, [issue]);
        Assert.NotNull((await ReloadAsync(issue)).ReopenedAt);

        // A note alone keeps it.
        await IssueStatusRules.SetAsync(db, [issue], null, "Looking into it", userId: null);
        Assert.NotNull((await ReloadAsync(issue)).ReopenedAt);

        await IssueStatusRules.SetAsync(db, [issue], IssueStatus.Ignored, null, userId: null);
        Assert.Null((await ReloadAsync(issue)).ReopenedAt);
    }

    private Task<Guid> ScanAsync(params (string Path, string[] Viewports)[] pages) => ScanAsync(ScanStatus.Completed, pages);

    /// <summary>A scan of the project with its pages checked; it starts now.</summary>
    private async Task<Guid> ScanAsync(ScanStatus status, params (string Path, string[] Viewports)[] pages)
    {
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = status,
            CreatedAt = now,
            StartedAt = now,
        };
        db.Scans.Add(scan);
        var sequence = 0;
        foreach (var (path, viewports) in pages)
        {
            db.ScanPages.Add(new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + path,
                Sequence = sequence++,
                Status = ScanPageStatus.Completed,
                Viewports = viewports,
            });
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return scan.Id;
    }

    private Task<long> IssueAsync(Guid scanId, params string[] paths) => IssueAsync(scanId, "logo", ["desktop"], paths);

    private Task<long> IssueAsync(Guid scanId, string[] viewports, params string[] paths) => IssueAsync(scanId, "logo", viewports, paths);

    /// <summary>Records that <paramref name="scanId"/> found the element's issue on these pages, as a scan does.</summary>
    private async Task<long> IssueAsync(Guid scanId, string element, string[] viewports, params string[] paths)
    {
        var fingerprint = IssueFingerprint.Compute(ScanIssueKind.Violation, "image-alt", element, null);
        var now = DateTimeOffset.UtcNow;
        var issue = await db.Issues.FirstOrDefaultAsync(i => i.ProjectId == projectId && i.Fingerprint == fingerprint.Fingerprint);
        if (issue is null)
        {
            issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                RuleId = "image-alt",
                FirstSeenAt = now,
            };
            db.Issues.Add(issue);
        }

        issue.LastSeenAt = now;
        issue.LastScanId = scanId;
        await db.SaveChangesAsync();

        foreach (var path in paths)
        {
            var pageId = await db.ScanPages.Where(p => p.ScanId == scanId && p.Url == "https://example.com" + path).Select(p => p.Id).SingleAsync();
            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scanId,
                PageId = pageId,
                IssueId = issue.Id,
                RuleId = "image-alt",
                Impact = "critical",
                Help = "Images must have alternative text",
                Viewports = viewports,
                Selector = "img",
            });
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return issue.Id;
    }

    private async Task<Guid> UserAsync()
    {
        var user = new Eqlio.Core.Accounts.EqlioUser { Id = Guid.NewGuid(), UserName = "a@example.org", Email = "a@example.org", CreatedAt = DateTimeOffset.UtcNow };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return user.Id;
    }

    private Task<Issue> ReloadAsync(long id) => db.Issues.AsNoTracking().SingleAsync(i => i.Id == id);
}
