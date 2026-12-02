using System.Text.Json.Serialization;
using Eqlio.Api;
using Eqlio.Core;
using Eqlio.Core.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetEqlioConnectionString();

builder.Services.AddEqlioData(connectionString);
builder.Services.AddHangfire(configuration => configuration.UseEqlioStorage(connectionString));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().Database.MigrateAsync();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapScanEndpoints();
app.MapFallbackToFile("index.html");

app.Run();
