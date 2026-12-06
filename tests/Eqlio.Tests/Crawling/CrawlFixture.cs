using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Core.Network;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// A database, a real browser and the test site, shared by the crawl tests. The browser is Chromium from
/// Playwright, so these tests need it installed (<c>dotnet run --project src/Eqlio.Worker -- install-browsers</c>).
/// </summary>
public sealed class CrawlFixture : IAsyncLifetime
{
    private readonly PostgresFixture _postgres = new();

    public TestSite Site { get; private set; } = null!;

    /// <summary>Allows the loopback address the test site listens on, and nothing else that is internal.</summary>
    public PageScanner Scanner { get; } = new(
        new ScanTargetPolicy(["127.0.0.1"]),
        new ScannerOptions { LinkTimeoutSeconds = 2, ExternalLinkDelayMs = 50 },
        NullLogger<PageScanner>.Instance);

    /// <summary>Screenshots of the crawl tests, in a directory removed afterwards.</summary>
    public EvidenceStore Evidence { get; } = new(Path.Combine(Path.GetTempPath(), "eqlio-tests-" + Guid.NewGuid().ToString("N")));

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();
        Site = await TestSite.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await Scanner.DisposeAsync();
        await Site.DisposeAsync();
        await _postgres.DisposeAsync();
        if (Directory.Exists(Evidence.Root))
        {
            Directory.Delete(Evidence.Root, recursive: true);
        }
    }

    public async Task<EqlioDbContext> NewDatabaseAsync()
    {
        var db = new EqlioDbContext(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(_postgres.NewDatabase()).Options);
        await db.Database.MigrateAsync();
        return db;
    }

    /// <summary>Creates a project and a waiting scan of it, as the API does.</summary>
    public static async Task<Scan> QueueScanAsync(
        EqlioDbContext db, string url, Action<ScanSettings>? configure = null, ScanMode mode = ScanMode.Site)
    {
        // Desktop only unless a test asks for more, so each page is loaded once; keyboard and layout checks only
        // where a test asks for them, so the other tests' findings stay those of the rule engine; the link check
        // likewise, so their requests stay those of the crawl.
        var settings = new ScanSettings
        {
            RequestDelayMs = 0, MaxPages = 50, Viewports = [ProjectRules.Desktop], KeyboardChecks = false, LayoutChecks = false,
            CheckLinks = false,
        };
        configure?.Invoke(settings);

        var now = DateTimeOffset.UtcNow;
        var projectId = Guid.CreateVersion7();
        var project = new Project
        {
            Id = projectId,
            // Project names are unique; a test may queue several scans in one database.
            Name = $"Test site {projectId}",
            BaseUrl = url,
            DefaultLanguage = "en",
            Settings = settings,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project.Id,
            Url = url,
            Mode = mode,
            Settings = settings.Copy(),
            CreatedAt = now,
        };

        db.Projects.Add(project);
        db.Scans.Add(scan);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return scan;
    }

    public ScanRunner Runner(EqlioDbContext db, Xunit.Abstractions.ITestOutputHelper? output = null) =>
        new(db, Scanner, Evidence, output is null ? NullLogger<ScanRunner>.Instance : new TestOutputLogger<ScanRunner>(output));
}

[CollectionDefinition(Name)]
public sealed class CrawlCollection : ICollectionFixture<CrawlFixture>
{
    public const string Name = "Crawl";
}
