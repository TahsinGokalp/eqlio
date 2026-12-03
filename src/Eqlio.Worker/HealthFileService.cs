using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Worker;

/// <summary>
/// Touches a file (<c>Health:FilePath</c>) every 30 seconds while the worker runs and can reach the database,
/// and removes it when it cannot. The container's health check looks at the file's age, so the worker needs
/// no port of its own.
/// </summary>
public sealed class HealthFileService(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<HealthFileService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var path = configuration["Health:FilePath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            bool healthy;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                healthy = await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().Database.CanConnectAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "The health check could not reach the database");
                healthy = false;
            }

            try
            {
                if (healthy)
                {
                    await File.WriteAllTextAsync(path, DateTimeOffset.UtcNow.ToString("O"), stoppingToken);
                }
                else
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not write the health file {Path}", path);
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
