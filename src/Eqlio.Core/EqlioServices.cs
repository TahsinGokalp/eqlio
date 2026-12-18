using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

    /// <summary>
    /// The AI provider layer. It makes no request until a provider is set up and a task is given a model on it.
    /// </summary>
    public static IServiceCollection AddEqlioAi(
        this IServiceCollection services, IConfiguration configuration, string contentRoot, KeyRingCertificates? keyRingCertificates = null)
    {
        services.Configure<AiOptions>(configuration.GetSection(AiOptions.Section));
        services.AddSingleton(SecretProtector.FromConfiguration(configuration, contentRoot, keyRingCertificates));
        services.AddSingleton<AiConcurrency>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AiService>();
        services.AddScoped<Ai.AltText.IAltTextSuggester, Ai.AltText.AltTextSuggester>();
        services.AddScoped<Ai.Review.IAiReviewer, Ai.Review.AiReviewer>();
        services.AddScoped<Ai.Summary.ScanSummarizer>();

        // Time-outs are per attempt and set by AiService; header values (the API key) never reach the logs. Redirects
        // are not followed, so a provider's answer cannot send the request (and its key) on to another address.
        services.AddHttpClient(AiService.HttpClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RedactLoggedHeaders(_ => true);
        return services;
    }

    /// <summary>
    /// Sending alerts: the job that sends a finished scan's e-mail and webhook events, and the webhook deliveries. Needs
    /// <see cref="AddEqlioAi"/> for the key ring and a <see cref="Network.ScanTargetPolicy"/> for webhook addresses.
    /// </summary>
    public static IServiceCollection AddEqlioAlerts(this IServiceCollection services, string? publicUrl)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IMailSender, SmtpMailSender>();
        services.AddSingleton(new AlertLinks(publicUrl));
        services.AddSingleton<WebhookClient>();
        services.AddScoped<IWebhookQueue, HangfireWebhookQueue>();
        services.AddScoped<WebhookDeliverer>();
        services.AddScoped<ScanAlerts>();
        services.AddScoped<IIssueNotificationQueue, HangfireIssueNotificationQueue>();
        services.AddScoped<IssueNotifications>();
        services.AddSingleton<DigestUnsubscribe>();
        services.AddScoped<WeeklyDigests>();
        services.AddSingleton<Trackers.TrackerHttp>();
        services.AddSingleton<Trackers.IIssueTrackerConnector, Trackers.GitHubConnector>();
        services.AddSingleton<Trackers.IIssueTrackerConnector, Trackers.GitLabConnector>();
        services.AddSingleton<Trackers.IIssueTrackerConnector>(sp => new Trackers.JiraConnector(sp.GetRequiredService<Trackers.TrackerHttp>(), cloud: true));
        services.AddSingleton<Trackers.IIssueTrackerConnector>(sp => new Trackers.JiraConnector(sp.GetRequiredService<Trackers.TrackerHttp>(), cloud: false));
        services.AddSingleton<Trackers.IIssueTrackerConnector, Trackers.AzureDevOpsConnector>();
        services.AddSingleton<Trackers.IssueTrackerConnectors>();
        services.AddScoped<Trackers.IIssueTrackerQueue, Trackers.HangfireIssueTrackerQueue>();
        services.AddScoped<Trackers.IssueTrackerSync>();
        return services;
    }
}
