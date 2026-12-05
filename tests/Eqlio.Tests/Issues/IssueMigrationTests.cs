using System.Security.Cryptography;
using System.Text;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Eqlio.Tests.Issues;

[Collection(PostgresCollection.Name)]
public sealed class IssueMigrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Fingerprints_lose_the_finding_type_and_an_element_stored_twice_becomes_one_issue()
    {
        var options = new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options;
        await using var db = new EqlioDbContext(options);
        var migrator = db.GetService<IMigrator>();
        var migrations = db.Database.GetMigrations().ToList();
        await migrator.MigrateAsync(migrations[migrations.FindIndex(m => m.EndsWith("_IssueFingerprintWithoutKind", StringComparison.Ordinal)) - 1]);

        var project = new Project { Id = Guid.CreateVersion7(), Name = "Example", BaseUrl = "https://example.com/", DefaultLanguage = "en", CreatedAt = DateTimeOffset.UtcNow };
        var first = NewScan(project.Id, DateTimeOffset.Parse("2026-11-01T10:00:00Z"));
        var second = NewScan(project.Id, DateTimeOffset.Parse("2026-11-02T10:00:00Z"));

        // Written as SQL: the project and scan entities have columns that later migrations add.
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Projects" ("Id", "Name", "BaseUrl", "DefaultLanguage", "Settings", "CreatedAt", "UpdatedAt")
            VALUES ({project.Id}, {project.Name}, {project.BaseUrl}, {project.DefaultLanguage}, CAST({"{}"} AS jsonb), {project.CreatedAt}, {project.CreatedAt})
            """);
        foreach (var scan in new[] { first, second })
        {
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "Scans" ("Id", "ProjectId", "Url", "Mode", "Status", "Settings", "LimitReached", "CancelRequested", "Attempts", "CreatedAt", "StartedAt")
                VALUES ({scan.Id}, {scan.ProjectId}, {scan.Url}, 'Page', 'Completed', CAST({"{}"} AS jsonb), FALSE, FALSE, 0, {scan.CreatedAt}, {scan.StartedAt})
                """);
        }

        // The contrast of one element: undecided in the first scan (and ignored by a person), failing in the second.
        var undecided = OldIssue(project.Id, ScanIssueKind.NeedsReview, "color-contrast", "main > p", first);
        undecided.Status = IssueStatus.Ignored;
        var failing = OldIssue(project.Id, ScanIssueKind.Violation, "color-contrast", "main > p", second);
        var image = OldIssue(project.Id, ScanIssueKind.Violation, "image-alt", "main > img", second);
        foreach (var issue in new[] { undecided, failing, image })
        {
            await InsertAsync(db, issue);
        }

        foreach (var occurrence in new[]
                 {
                     Occurrence(first, undecided, ScanIssueKind.NeedsReview),
                     Occurrence(second, failing, ScanIssueKind.Violation),
                     Occurrence(second, image, ScanIssueKind.Violation),
                 })
        {
            await InsertAsync(db, occurrence);
        }

        // Written as SQL: later migrations add columns to the table.
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "IssueStatusChanges" ("IssueId", "FromStatus", "ToStatus", "NoteChanged", "ReviewChanged", "Cause", "ChangedAt")
            VALUES ({undecided.Id}, 'Open', 'Ignored', FALSE, FALSE, 'Manual', {first.CreatedAt})
            """);
        db.ChangeTracker.Clear();

        await migrator.MigrateAsync();

        var issues = await db.Issues.AsNoTracking().OrderBy(i => i.Id).ToListAsync();
        Assert.Equal([failing.Id, image.Id], issues.Select(i => i.Id));

        // The one found last is kept, with its type and status, and the earliest first-seen date.
        var contrast = issues[0];
        var expected = IssueFingerprint.Compute("color-contrast", "main > p", "<p>");
        Assert.Equal((expected.Fingerprint, expected.Signature), (contrast.Fingerprint, contrast.Signature));
        Assert.Equal(ScanIssueKind.Violation, contrast.Kind);
        Assert.Equal(IssueStatus.Open, contrast.Status);
        Assert.Equal(first.CreatedAt, contrast.FirstSeenAt);
        Assert.Equal(second.Id, contrast.LastScanId);
        Assert.Equal(IssueFingerprint.Compute("image-alt", "main > img", "<p>").Fingerprint, issues[1].Fingerprint);

        // Both occurrences and the status history now belong to it; each occurrence keeps its own type.
        var occurrences = await db.ScanIssues.AsNoTracking().Where(o => o.RuleId == "color-contrast").OrderBy(o => o.Id).ToListAsync();
        Assert.All(occurrences, o => Assert.Equal((contrast.Id, contrast.Fingerprint), (o.IssueId!.Value, o.Fingerprint)));
        Assert.Equal([ScanIssueKind.NeedsReview, ScanIssueKind.Violation], occurrences.Select(o => o.Kind));
        Assert.Equal(contrast.Id, (await db.IssueStatusChanges.AsNoTracking().SingleAsync()).IssueId);
    }

    private static Scan NewScan(Guid projectId, DateTimeOffset at) => new()
    {
        Id = Guid.CreateVersion7(),
        ProjectId = projectId,
        Url = "https://example.com/",
        Mode = ScanMode.Page,
        Status = ScanStatus.Completed,
        CreatedAt = at,
        StartedAt = at,
    };

    /// <summary>An issue as scans stored it before: the type is the first line of the signature.</summary>
    private static Issue OldIssue(Guid projectId, ScanIssueKind kind, string ruleId, string path, Scan scan)
    {
        var signature = $"{kind}\n{IssueFingerprint.Signature(ruleId, path, "<p>")}";
        return new Issue
        {
            ProjectId = projectId,
            Fingerprint = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(signature))),
            Signature = signature,
            Kind = kind,
            RuleId = ruleId,
            FirstSeenAt = scan.CreatedAt,
            LastSeenAt = scan.CreatedAt,
            LastScanId = scan.Id,
        };
    }

    /// <summary>Written as SQL: the issue entity has columns that later migrations add.</summary>
    private static async Task InsertAsync(EqlioDbContext db, Issue issue)
    {
        var kind = issue.Kind.ToString();
        var status = issue.Status.ToString();
        issue.Id = (await db.Database.SqlQuery<long>($"""
            INSERT INTO "Issues" ("ProjectId", "Fingerprint", "Signature", "Kind", "RuleId", "FirstSeenAt", "LastSeenAt", "LastScanId", "Status")
            VALUES ({issue.ProjectId}, {issue.Fingerprint}, {issue.Signature}, {kind}, {issue.RuleId}, {issue.FirstSeenAt}, {issue.LastSeenAt}, {issue.LastScanId}, {status})
            RETURNING "Id" AS "Value"
            """).ToListAsync()).Single();
    }

    /// <summary>Written as SQL: the scan issue entity has columns that later migrations add.</summary>
    private static async Task InsertAsync(EqlioDbContext db, ScanIssue occurrence)
    {
        var kind = occurrence.Kind.ToString();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "ScanIssues" ("ScanId", "IssueId", "Fingerprint", "Kind", "RuleId", "Impact", "Help", "Tags", "Viewports", "Selector")
            VALUES ({occurrence.ScanId}, {occurrence.IssueId}, {occurrence.Fingerprint}, {kind}, {occurrence.RuleId}, {occurrence.Impact},
                    {occurrence.Help}, {occurrence.Tags}, {occurrence.Viewports}, {occurrence.Selector})
            """);
    }

    private static ScanIssue Occurrence(Scan scan, Issue issue, ScanIssueKind kind) => new()
    {
        ScanId = scan.Id,
        IssueId = issue.Id,
        Fingerprint = issue.Fingerprint,
        Kind = kind,
        RuleId = issue.RuleId,
        Impact = "serious",
        Help = issue.RuleId,
        Viewports = ["desktop"],
        Selector = "p",
    };
}
