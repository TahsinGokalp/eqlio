using Eqlio.Core;
using Eqlio.Core.Ai;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Fixes;
using Eqlio.Scanner.Network;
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
builder.Services.AddHostedService<Eqlio.Worker.ScanRecoveryService>();
builder.Services.AddHostedService<Eqlio.Worker.HealthFileService>();
builder.Services.AddScoped<IScanRunner, ScanRunner>();
builder.Services.AddScoped<IFixChecker, FixChecker>();
builder.Services.AddScoped<IReportBuilder, ReportBuilder>();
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

// Reports are asked for by someone waiting to download them, so they do not wait behind scans either.
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [HangfireReportQueue.Queue];
    options.WorkerCount = builder.Configuration.GetValue("Scanner:ReportConcurrency", 1);
});

await builder.Build().RunAsync();

return 0;
