using Eqlio.Core;
using Eqlio.Core.Ai;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Fixes;
using Eqlio.Core.Network;
using Eqlio.Scanner.Reports;
using Hangfire;
using Microsoft.Extensions.DependencyInjection.Extensions;

// Downloads the browser the scanner needs, with its system libraries. Used while building the container image.
// Scans run headless, so the smaller headless shell is enough; the full browser is not installed.
if (args is ["install-browsers", ..])
{
    return Microsoft.Playwright.Program.Main(["install", "--with-deps", "--only-shell", "chromium"]);
}

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetEqlioConnectionString();

builder.Services.AddEqlioData(connectionString);
builder.Services.AddSingleton(ScanTargetPolicy.FromConfiguration(builder.Configuration));
builder.Services.AddSingleton(ScannerOptions.FromConfiguration(builder.Configuration));
builder.Services.AddSingleton(EvidenceStore.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath));
builder.Services.AddSingleton<PageScanner>();
// The sign-in details of scanned sites have a key ring of their own, which the API and the worker share. The key
// ring of the other secrets stays with the API.
builder.Services.AddSingleton(Eqlio.Core.Projects.SiteCredentialProtector.FromConfiguration(
    builder.Configuration,
    builder.Environment.ContentRootPath,
    KeyRingCertificates.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath)));
builder.Services.AddHostedService<Eqlio.Worker.ScanRecoveryService>();
builder.Services.AddHostedService<Eqlio.Worker.HealthFileService>();
builder.Services.AddScoped<IScanRunner, ScanRunner>();
builder.Services.AddScoped<IFixChecker, FixChecker>();
builder.Services.AddScoped<Eqlio.Core.Ai.AltText.IAltTextCapturer, Eqlio.Scanner.AltText.AltTextCapturer>();
builder.Services.AddScoped<Eqlio.Core.Ai.AltText.IAltTextQueue, Eqlio.Core.Ai.AltText.HangfireAltTextQueue>();
builder.Services.AddScoped<Eqlio.Core.Ai.Review.IAiReviewReader, Eqlio.Scanner.AiReview.AiReviewReader>();
builder.Services.AddScoped<Eqlio.Core.Ai.Review.IAiReviewQueue, Eqlio.Core.Ai.Review.HangfireAiReviewQueue>();
builder.Services.AddScoped<IReportBuilder, ReportBuilder>();
builder.Services.AddScoped<IAuditReportBuilder, AuditReportBuilder>();
builder.Services.AddScoped<IScheduledScanStarter, ScheduledScanStarter>();
builder.Services.AddScoped<Eqlio.Core.Retention.IRetentionJob, Eqlio.Core.Retention.RetentionJob>();
// The API's job server sends the alerts: it holds the key ring the mail password and webhook secrets are encrypted with.
builder.Services.AddScoped<Eqlio.Core.Alerts.IScanAlertQueue, Eqlio.Core.Alerts.HangfireScanAlertQueue>();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddHangfire(configuration => configuration.UseEqlioStorage(connectionString));
builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = builder.Configuration.GetValue("Scanner:Concurrency", 2);
});

// Fix checks take seconds and someone is waiting for them, so they have their own queue and do not wait behind scans.
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [HangfireFixCheckQueue.Queue];
    options.WorkerCount = builder.Configuration.GetValue("Scanner:FixCheckConcurrency", 2);
});

// Images for alternative-text suggestions and pages for AI reviews: a batch can hold every image of a scan, so it waits behind nothing else
// and nothing else waits behind it.
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [Eqlio.Core.Ai.AltText.HangfireAltTextQueue.CaptureQueue];
    options.WorkerCount = builder.Configuration.GetValue("Scanner:AltTextConcurrency", 1);
});

// Reports are asked for by someone waiting to download them, so they do not wait behind scans either.
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [HangfireReportQueue.Queue];
    options.WorkerCount = builder.Configuration.GetValue("Scanner:ReportConcurrency", 1);
});

// Scheduled scans run on their own queue, so how many run at once has its own limit and does not hold back scans
// someone started. The recurring jobs that start them only take a moment and have a queue of their own as well.
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [ScheduledScans.ScanQueue];
    options.WorkerCount = builder.Configuration.GetValue("Scanner:ScheduledConcurrency", 1);
});
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [ScheduledScans.StartQueue];
    options.WorkerCount = 1;
});

var host = builder.Build();

// Where the API copies do not migrate the database when they start (the Helm chart), the worker waits for the
// migrate job too, so that its jobs never run against an older schema.
if (builder.Configuration.GetValue("Database:WaitForMigrations", false))
{
    await using var scope = host.Services.CreateAsyncScope();
    await Eqlio.Core.Data.DatabaseMigrations.WaitAsync(
        scope.ServiceProvider.GetRequiredService<Eqlio.Core.Data.EqlioDbContext>(),
        host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Eqlio.Worker.Startup"),
        Eqlio.Core.Data.DatabaseMigrations.WaitTimeout(builder.Configuration),
        TimeSpan.FromSeconds(5));
}

// The nightly clean-up under the retention rules runs on the queue of the recurring jobs.
Eqlio.Core.Retention.RetentionSchedule.Register(host.Services.GetRequiredService<IRecurringJobManager>(), builder.Configuration);

await host.RunAsync();

return 0;
