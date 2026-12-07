using Eqlio.Api.Accounts;
using Eqlio.Core;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>
/// <c>migrate</c>: applies the database migrations and makes the first key of each key ring, then exits. Run once
/// per upgrade before the API copies start (the Helm chart runs it as a job), with <c>Database:MigrateOnStart</c>
/// set to false on the copies, so that several copies neither migrate the same database at once nor each make
/// a key of their own in a shared key ring.
/// </summary>
public static class MigrateCommand
{
    public const string Name = "migrate";

    public static bool IsCommand(string[] args) => args is [Name];

    public static async Task<int> RunAsync(IConfiguration configuration, string contentRoot)
    {
        var certificates = KeyRingCertificates.FromConfiguration(configuration, contentRoot);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddSingleton(TimeProvider.System);
        services.AddEqlioData(configuration.GetEqlioConnectionString());
        services.AddEqlioAccounts(configuration, certificates);
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            await db.Database.MigrateAsync();
            Console.WriteLine(pending.Count == 0
                ? "The database is up to date."
                : $"Applied {pending.Count} migration(s); the last is {pending[^1]}.");
        }

        // The session key ring is in the database; the other two are directories (see SecretProtector and
        // SiteCredentialProtector). Protecting a value makes a key ring's first key when it has none.
        provider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Eqlio.KeyRingCheck").Protect("check");
        SecretProtector.FromConfiguration(configuration, contentRoot, certificates).Protect("check", "Eqlio.KeyRingCheck");
        SiteCredentialProtector.FromConfiguration(configuration, contentRoot, certificates).EnsureKey();
        Console.WriteLine("The key rings are ready.");
        return 0;
    }
}
