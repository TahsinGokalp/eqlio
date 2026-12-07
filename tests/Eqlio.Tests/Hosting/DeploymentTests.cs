using Eqlio.Api;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Hosting;

/// <summary>Several API copies: the migrate command, waiting for it, and the start-up warnings.</summary>
[Collection(PostgresCollection.Name)]
public sealed class DeploymentTests(PostgresFixture postgres) : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "eqlio-deployment-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task The_migrate_command_applies_the_migrations_and_makes_every_key_ring()
    {
        var connectionString = postgres.NewDatabase();
        var configuration = Configuration(connectionString);

        Assert.Equal(0, await MigrateCommand.RunAsync(configuration, directory));
        // Running it again on an up-to-date database changes nothing and succeeds.
        Assert.Equal(0, await MigrateCommand.RunAsync(configuration, directory));

        await using var db = NewContext(connectionString);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await db.DataProtectionKeys.CountAsync());
        Assert.Single(Directory.GetFiles(Path.Combine(directory, "keys"), "key-*.xml"));
        Assert.Single(Directory.GetFiles(Path.Combine(directory, "site-keys"), "key-*.xml"));
        Assert.Empty(DeploymentChecks.Warnings(Configuration(connectionString, replicas: 2, shared: true), directory));
    }

    [Fact]
    public async Task Waiting_returns_once_the_database_is_migrated()
    {
        var connectionString = postgres.NewDatabase();
        await using var db = NewContext(connectionString);

        var wait = DatabaseMigrations.WaitAsync(db, NullLogger.Instance, TimeSpan.FromMinutes(1), TimeSpan.FromMilliseconds(100));
        await Task.Delay(300);
        Assert.False(wait.IsCompleted);

        await using (var migrator = NewContext(connectionString))
        {
            await migrator.Database.MigrateAsync();
        }

        await wait.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Waiting_gives_up_after_the_timeout()
    {
        await using var db = NewContext(postgres.NewDatabase());

        await Assert.ThrowsAsync<TimeoutException>(() =>
            DatabaseMigrations.WaitAsync(db, NullLogger.Instance, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(50)));
    }

    [Fact]
    public void One_copy_needs_no_warning()
    {
        Assert.Empty(DeploymentChecks.Warnings(Configuration("Host=unused", replicas: 1, shared: false, migrateOnStart: true), directory));
    }

    [Fact]
    public void Several_copies_without_shared_volumes_or_keys_are_warned_about()
    {
        var warnings = DeploymentChecks.Warnings(
            Configuration("Host=unused", replicas: 3, shared: false, migrateOnStart: true), directory);

        Assert.Contains(warnings, warning => warning.Contains("Deployment:SharedVolumes"));
        Assert.Contains(warnings, warning => warning.Contains("Database:MigrateOnStart"));
        Assert.Contains(warnings, warning => warning.Contains("Secrets:KeysPath"));
        Assert.Contains(warnings, warning => warning.Contains("Secrets:SiteKeysPath"));
    }

    [Fact]
    public async Task The_api_waits_for_the_migrations_instead_of_applying_them()
    {
        var connectionString = postgres.NewDatabase();
        await using (var migrator = NewContext(connectionString))
        {
            await migrator.Database.MigrateAsync();
        }

        await using var app = new EqlioApp(connectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateOnStart"] = "false",
            ["Deployment:ApiReplicas"] = "2",
            ["Deployment:SharedVolumes"] = "true",
        });

        var response = await app.NewClient().Http.GetAsync("/healthz");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        // The key rings were not made by a migrate run, so the start-up check says so.
        Assert.Contains(app.Logs, line => line.Contains("holds no key yet"));
    }

    private IConfiguration Configuration(
        string connectionString, int replicas = 1, bool shared = false, bool migrateOnStart = false) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["Secrets:KeysPath"] = Path.Combine(directory, "keys"),
            ["Secrets:SiteKeysPath"] = Path.Combine(directory, "site-keys"),
            ["Deployment:ApiReplicas"] = replicas.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Deployment:SharedVolumes"] = shared ? "true" : "false",
            ["Database:MigrateOnStart"] = migrateOnStart ? "true" : "false",
        }).Build();

    private static EqlioDbContext NewContext(string connectionString) =>
        new(new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(connectionString).Options);
}
