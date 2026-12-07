using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Data;

/// <summary>
/// Waiting for the database schema when something else applies the migrations: on Kubernetes the API's
/// <c>migrate</c> command runs once as a job, and the API copies and the workers wait for it instead of migrating
/// the same database at the same time.
/// </summary>
public static class DatabaseMigrations
{
    /// <summary>
    /// Returns once the database has every migration this build knows; waits while it cannot be reached or still has
    /// pending migrations.
    /// </summary>
    /// <exception cref="TimeoutException">The database was not up to date within <paramref name="timeout"/>.</exception>
    public static async Task WaitAsync(
        EqlioDbContext db, ILogger logger, TimeSpan timeout, TimeSpan interval, CancellationToken cancellationToken = default)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            string reason;
            try
            {
                var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Count();
                if (pending == 0)
                {
                    return;
                }

                reason = $"{pending} migration(s) not applied yet";
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                reason = "the database cannot be reached: " + exception.GetBaseException().Message;
            }

            if (DateTimeOffset.UtcNow >= deadline)
            {
                throw new TimeoutException(
                    $"The database was not up to date after {timeout.TotalSeconds:0} seconds ({reason}). " +
                    "Run the migrate command once (the Helm chart runs it as a job), or set Database:MigrateOnStart to true.");
            }

            logger.LogInformation("Waiting for the database migrations: {Reason}", reason);
            await Task.Delay(interval, cancellationToken);
        }
    }

    /// <summary>The wait from the <c>Database:MigrationWaitSeconds</c> setting (10 minutes when not set).</summary>
    public static TimeSpan WaitTimeout(IConfiguration configuration) =>
        TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Database:MigrationWaitSeconds", 600)));
}
