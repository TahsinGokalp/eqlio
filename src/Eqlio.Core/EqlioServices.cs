using Eqlio.Core.Data;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Core;

public static class EqlioServices
{
    public static string GetEqlioConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("The connection string 'ConnectionStrings:Default' is not configured.");

    public static IServiceCollection AddEqlioData(this IServiceCollection services, string connectionString) =>
        services.AddDbContext<EqlioDbContext>(options => options.UseNpgsql(connectionString));

    public static IGlobalConfiguration UseEqlioStorage(this IGlobalConfiguration configuration, string connectionString) =>
        configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions { QueuePollInterval = TimeSpan.FromSeconds(2) });
}
