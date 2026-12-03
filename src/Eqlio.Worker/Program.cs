using Eqlio.Core;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Network;
using Hangfire;

// Downloads the browser the scanner needs. Used while building the container image.
if (args is ["install-browsers", ..])
{
    return Microsoft.Playwright.Program.Main(["install", "--with-deps", "chromium"]);
}

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetEqlioConnectionString();

builder.Services.AddEqlioData(connectionString);
builder.Services.AddSingleton(ScanTargetPolicy.FromConfiguration(builder.Configuration));
builder.Services.AddSingleton(ScannerOptions.FromConfiguration(builder.Configuration));
builder.Services.AddSingleton(EvidenceStore.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath));
builder.Services.AddSingleton<PageScanner>();
builder.Services.AddHostedService<Eqlio.Worker.ScanRecoveryService>();
builder.Services.AddScoped<IScanRunner, ScanRunner>();
builder.Services.AddHangfire(configuration => configuration.UseEqlioStorage(connectionString));
builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = builder.Configuration.GetValue("Scanner:Concurrency", 2);
});

await builder.Build().RunAsync();

return 0;
