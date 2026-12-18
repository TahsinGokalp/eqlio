using System.Text.Json.Serialization;
using Eqlio.Api;
using Eqlio.Api.Accounts;
using Eqlio.Api.Ai;
using Eqlio.Api.Alerts;
using Eqlio.Api.AudioVersions;
using Eqlio.Api.Audits;
using Eqlio.Api.ContentPages;
using Eqlio.Api.Mcp;
using Eqlio.Api.Organization;
using Eqlio.Api.Projects;
using Eqlio.Api.Sharing;
using Eqlio.Api.SignLanguage;
using Eqlio.Api.Toolbar;
using Eqlio.Core;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Hangfire;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetEqlioConnectionString();

// Emergency commands for an owner locked out of the interface (docs/single-sign-on.md#locked-out).
if (EmergencyCommands.IsCommand(args))
{
    Environment.ExitCode = await EmergencyCommands.RunAsync(args, builder.Configuration, builder.Environment.ContentRootPath);
    return;
}

// Applying the migrations once, before the API copies start (docs/install.md#kubernetes).
if (MigrateCommand.IsCommand(args))
{
    Environment.ExitCode = await MigrateCommand.RunAsync(builder.Configuration, builder.Environment.ContentRootPath);
    return;
}

// The host's request lines carry the path, which for a shared report holds the link's secret (see SharedReportEndpoints).
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddEqlioData(connectionString);
builder.Services.Configure<ReportSharingOptions>(builder.Configuration.GetSection(ReportSharingOptions.Section));
builder.Services.AddHangfire(configuration => configuration.UseEqlioStorage(connectionString));
// Both key rings are encrypted with this certificate when one is configured; otherwise they are stored as they are.
var keyRingCertificates = KeyRingCertificates.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddEqlioAccounts(builder.Configuration, keyRingCertificates);
builder.Services.AddEqlioSingleSignOn(builder.Configuration);
builder.Services.AddEqlioAi(builder.Configuration, builder.Environment.ContentRootPath, keyRingCertificates);
builder.Services.AddSingleton(Eqlio.Core.Projects.SiteCredentialProtector.FromConfiguration(
    builder.Configuration, builder.Environment.ContentRootPath, keyRingCertificates));
builder.Services.AddScoped<Eqlio.Core.Ai.IFixCheckQueue, Eqlio.Core.Ai.HangfireFixCheckQueue>();
builder.Services.AddScoped<Eqlio.Core.Ai.AltText.IAltTextQueue, Eqlio.Core.Ai.AltText.HangfireAltTextQueue>();
builder.Services.AddScoped<Eqlio.Core.Ai.Review.IAiReviewQueue, Eqlio.Core.Ai.Review.HangfireAiReviewQueue>();
builder.Services.AddScoped<Eqlio.Core.Reports.IReportQueue, Eqlio.Core.Reports.HangfireReportQueue>();
builder.Services.AddScoped<Eqlio.Core.Reports.IAuditReportQueue, Eqlio.Core.Reports.HangfireAuditReportQueue>();
builder.Services.AddSingleton(Eqlio.Core.Network.ScanTargetPolicy.FromConfiguration(builder.Configuration));
builder.Services.AddEqlioAlerts(Hosting.PublicUrl(builder.Configuration));
// Alerts are sent here rather than by the worker, because the key ring that encrypts the mail password and webhook
// secrets is the API's. Sending them takes little, so one small job server is enough.
if (builder.Configuration.GetValue("Alerts:RunJobs", true))
{
    builder.Services.AddHangfireServer(options =>
    {
        options.Queues = [Eqlio.Core.Alerts.ScanAlerts.Queue];
        options.WorkerCount = builder.Configuration.GetValue("Alerts:Concurrency", 2);
    });
}

// Alternative-text suggestions are asked of the model here for the same reason: the AI keys' key ring is the API's.
if (builder.Configuration.GetValue("Ai:RunJobs", true))
{
    builder.Services.AddHangfireServer(options =>
    {
        options.Queues = [Eqlio.Core.Ai.AltText.HangfireAltTextQueue.SuggestQueue];
        options.WorkerCount = builder.Configuration.GetValue("Ai:AltTextConcurrency", 1);
    });
}

builder.Services.AddSingleton(EvidenceStore.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath));
builder.Services.AddProblemDetails(options =>
    // Without a trace id, the same failure gets the same answer (sign-in relies on this).
    options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions.Remove("traceId"));
builder.Services.Configure<SignLanguageOptions>(builder.Configuration.GetSection(SignLanguageOptions.Section));
builder.Services.AddSingleton<SignLanguageRenditions>();
builder.Services.AddHostedService(services => services.GetRequiredService<SignLanguageRenditions>());
builder.Services.Configure<AudioVersionOptions>(builder.Configuration.GetSection(AudioVersionOptions.Section));
builder.Services.AddHttpClient(SpeechEngine.HttpClientName, client => client.Timeout = Timeout.InfiniteTimeSpan);
builder.Services.AddSingleton<SpeechEngine>();
builder.Services.AddSingleton<AudioVersionAudio>();
builder.Services.Configure<ContentPageOptions>(builder.Configuration.GetSection(ContentPageOptions.Section));
// A wrong address would end up on printed codes; it stops the start instead.
ContentPageOptions.Validate(builder.Configuration[$"{ContentPageOptions.Section}:BaseUrl"]);
builder.Services.AddHostedService(services => services.GetRequiredService<AudioVersionAudio>());
builder.Services.AddSingleton(ToolbarScript.Load(builder.Configuration, builder.Environment.ContentRootPath));
builder.Services.AddEqlioOpenApi();
builder.Services.AddEqlioMcp(builder.Configuration);
builder.Services.AddEqlioReverseProxy(builder.Configuration);
builder.Services.AddSingleton(new PublicAddress(Hosting.PublicUrl(builder.Configuration)));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
});

var app = builder.Build();

// First, so that nothing after it sees a shared link's secret in the path; routing, which would otherwise run first, follows it.
app.UseSharedReportPath();
app.UseRouting();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
    var startup = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Eqlio.Api.Startup");
    if (app.Configuration.GetValue("Database:MigrateOnStart", true))
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        // Another process applies them: the migrate command, which the Helm chart runs as a job.
        await DatabaseMigrations.WaitAsync(
            db, startup, DatabaseMigrations.WaitTimeout(app.Configuration), TimeSpan.FromSeconds(5));
    }

    foreach (var warning in DeploymentChecks.Warnings(app.Configuration, app.Environment.ContentRootPath))
    {
        startup.LogWarning("{Warning}", warning);
    }

    if (app.Configuration.GetValue("Alerts:RunJobs", true))
    {
        Eqlio.Core.Alerts.WeeklyDigests.Register(scope.ServiceProvider.GetRequiredService<IRecurringJobManager>());
    }
}

// Behind a reverse proxy: the client's address and scheme, when the proxy is trusted (see Hosting).
app.UseForwardedHeaders();

// Error answers without a body (404, 401, 409 …) become problem details.
app.UseStatusCodePages();
app.UseSecurityHeaders();
app.UseDefaultFiles();
app.UseStaticFiles();

// The MCP endpoint refuses requests from other sites' pages before anything else of them is read.
app.UseMiddleware<McpOriginCheck>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<RoleMiddleware>();
app.UseRateLimiter();

app.MapGet("/healthz", async (EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new HealthDto("ok"))
            : Results.Json(new HealthDto("database unavailable"), statusCode: StatusCodes.Status503ServiceUnavailable))
    .WithTags("Health")
    .WithSummary("Health check: the API is running and can reach the database")
    .Produces<HealthDto>()
    .Produces<HealthDto>(StatusCodes.Status503ServiceUnavailable);
// The visitor toolbar for other sites; no session and readable from any origin.
app.MapToolbarScript();
// Sign-language videos for visitors: the list the toolbar reads, the files and the embeddable player.
app.MapSignLanguagePublicEndpoints();
app.MapOpenApi(ApiDocumentation.DocumentPath).ExcludeFromDescription();
// Shared reports for people without an account; the link's secret opens that one report only.
app.MapSharedReportEndpoints();
// Accessible content pages that QR codes on printed material open; no session, no cookie, nothing about the visitor kept.
app.MapContentPagePublicEndpoints();
// Turning the weekly digest off by the link in a digest; the link's signed token names the one user it is for.
app.MapDigestUnsubscribe();
// The SAML identity provider posts its response from its own site, so it cannot carry a request token.
app.MapSamlAssertionConsumer();
app.MapEqlioMcp();

// Every API endpoint needs a signed-in user whose role allows it (see Roles and docs/roles.md) and, for changes, a request token
// (or an API token that may write), unless it opts out explicitly (first-run setup, sign-in, session state).
var api = app.MapGroup("/api")
    .RequireAuthorization()
    .AddEndpointFilter<TokenScopeFilter>()
    .AddEndpointFilter<AntiforgeryFilter>();
api.MapAccountEndpoints();
api.MapSingleSignOnEndpoints();
api.MapSamlEndpoints();
api.MapLdapEndpoints();
api.MapApiTokenEndpoints();
api.MapUserEndpoints();
Eqlio.Api.Teams.TeamEndpoints.MapTeamEndpoints(api);
api.MapAuditLogEndpoints();
api.MapProjectEndpoints();
api.MapAuthenticationEndpoints();
api.MapFlowEndpoints();
api.MapScanEndpoints();
api.MapDocumentEndpoints();
api.MapLinkEndpoints();
api.MapMediaEndpoints();
api.MapContrastColorEndpoints();
api.MapIssueEndpoints();
api.MapRuleEndpoints();
api.MapAiEndpoints();
api.MapExplanationEndpoints();
api.MapFixEndpoints();
api.MapAltTextEndpoints();
api.MapAiReviewEndpoints();
api.MapSummaryEndpoints();
api.MapAssistantEndpoints();
api.MapReportEndpoints();
api.MapToolbarEndpoints();
api.MapSignLanguageEndpoints();
api.MapAudioVersionEndpoints();
api.MapContentPageEndpoints();
api.MapAppearanceEndpoints();
api.MapReportBrandingEndpoints();
api.MapStorageEndpoints();
api.MapMailSettingsEndpoints();
api.MapDigestSettingsEndpoints();
api.MapAlertEndpoints();
Eqlio.Api.Trackers.IssueTrackerEndpoints.MapIssueTrackerEndpoints(api);
api.MapAuditEndpoints();
api.MapAuditChecklistEndpoints();
api.MapAuditWorkspaceEndpoints();
api.MapGuidedTestEndpoints();
api.MapAuditTableEndpoints();
api.MapTurkeyReviewEndpoints();
api.MapUserTestEndpoints();
api.MapStatementEndpoints();
api.MapConformanceReportEndpoints();
api.MapReportShareEndpoints();
// A plain catch-all: the default fallback pattern skips paths that look like files
// (/api/x.json), which would otherwise reach the interface's index.html.
api.MapFallback("{*path}", () => Results.NotFound()).RequireRole(Eqlio.Core.Accounts.UserRole.Viewer).ExcludeFromDescription();

app.MapFallbackToFile("index.html").ExcludeFromDescription();

app.Run();

public record HealthDto(string Status);

/// <summary>The installation's public address from the <c>PublicUrl</c> setting, or null.</summary>
public record PublicAddress(string? Url);

/// <summary>An error answered with a machine-readable code, for example <c>notConfigured</c>.</summary>
public record ErrorCodeDto(string Code);
