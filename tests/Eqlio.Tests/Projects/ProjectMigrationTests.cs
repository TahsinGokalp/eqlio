using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

[Collection(PostgresCollection.Name)]
public sealed class ProjectMigrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Existing_scans_move_into_one_project_per_site()
    {
        var options = new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options;
        await using var db = new EqlioDbContext(options);
        var migrator = db.GetService<IMigrator>();

        var migrations = db.Database.GetMigrations().ToList();
        var beforeProjects = migrations[migrations.FindIndex(m => m.EndsWith("_Projects", StringComparison.Ordinal)) - 1];
        await migrator.MigrateAsync(beforeProjects);

        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Scans" ("Id", "Url", "Status", "CreatedAt") VALUES
              ('0193b0e0-0000-7000-8000-000000000001', 'https://example.com/', 'Completed', '2026-11-01T10:00:00Z'),
              ('0193b0e0-0000-7000-8000-000000000002', 'https://example.com/about?x=1', 'Failed', '2026-11-02T10:00:00Z'),
              ('0193b0e0-0000-7000-8000-000000000003', 'http://localhost:8080/page', 'Completed', '2026-11-03T10:00:00Z');
            INSERT INTO "ScanIssues" ("ScanId", "RuleId", "Impact", "Help", "Tags") VALUES
              ('0193b0e0-0000-7000-8000-000000000001', 'image-alt', 'critical', 'Images need text', ARRAY[]::text[]);
            """);

        await migrator.MigrateAsync();

        var projects = await db.Projects.Include(p => p.Scans).OrderBy(p => p.Name).ToListAsync();
        Assert.Equal(["example.com", "localhost:8080"], projects.Select(p => p.Name));
        Assert.Equal(["https://example.com/", "http://localhost:8080/"], projects.Select(p => p.BaseUrl));
        Assert.Equal(2, projects[0].Scans.Count);
        Assert.Single(projects[1].Scans);
        Assert.Equal(DateTimeOffset.Parse("2026-11-01T10:00:00Z"), projects[0].CreatedAt);
        Assert.All(projects, p =>
        {
            Assert.Equal("en", p.DefaultLanguage);
            Assert.Equal(100, p.Settings.MaxPages);
            Assert.Equal(["desktop"], p.Settings.Viewports);
            Assert.Equal("2.2", p.Settings.WcagVersion);
            Assert.Equal("AA", p.Settings.WcagLevel);
            Assert.True(p.Settings.UseSitemap);
            Assert.True(p.Settings.FollowLinks);
            Assert.Equal(10, p.Settings.MaxDepth);
            Assert.True(p.Settings.RespectRobotsTxt);
            Assert.Equal(500, p.Settings.RequestDelayMs);
        });
        Assert.Equal(1, await db.ScanIssues.CountAsync());

        // Each earlier scan becomes a single-page scan with one page holding its results.
        var scans = await db.Scans.Include(s => s.Pages).Include(s => s.Issues).OrderBy(s => s.CreatedAt).ToListAsync();
        Assert.All(scans, scan =>
        {
            Assert.Equal(Core.Scans.ScanMode.Page, scan.Mode);
            Assert.Equal(100, scan.Settings.MaxPages);
            Assert.True(scan.Settings.RespectRobotsTxt);
            var page = Assert.Single(scan.Pages);
            Assert.Equal(scan.Url, page.Url);
        });
        Assert.Equal(Core.Scans.ScanPageStatus.Failed, scans[1].Pages[0].Status);
        Assert.Equal(scans[0].Pages[0].Id, Assert.Single(scans[0].Issues).PageId);

        // Results stored before mobile checks were all found at desktop size.
        Assert.Equal(["desktop"], scans[0].Pages[0].Viewports);
        Assert.Empty(scans[1].Pages[0].Viewports);
        Assert.Equal(["desktop"], scans[0].Issues[0].Viewports);
    }
}
