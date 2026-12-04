using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Hangfire;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Scheduling;

[Collection(PostgresCollection.Name)]
public sealed class ScheduleApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task A_new_project_has_no_schedule()
    {
        var id = await CreateProjectAsync();

        var project = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{id}");
        var schedule = project.GetProperty("schedule");
        Assert.Equal(JsonValueKind.Null, schedule.GetProperty("schedule").ValueKind);
        Assert.Equal(JsonValueKind.Null, schedule.GetProperty("nextRunAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, schedule.GetProperty("lastRunAt").ValueKind);
        Assert.Empty(RecurringJobs());
    }

    [Fact]
    public async Task Weekly_schedule_is_stored_with_its_recurring_job_and_next_run()
    {
        var id = await CreateProjectAsync();

        var response = await admin.PutAsync($"/api/projects/{id}/schedule", new
        {
            frequency = "Weekly",
            days = new[] { "friday", "monday", "monday" },
            dayOfMonth = 12,
            time = "09:30",
            timeZone = "Europe/Istanbul",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var schedule = body.GetProperty("schedule");
        Assert.Equal("weekly", schedule.GetProperty("frequency").GetString());
        Assert.Equal(["monday", "friday"], schedule.GetProperty("days").EnumerateArray().Select(day => day.GetString()));
        Assert.Equal("09:30", schedule.GetProperty("time").GetString());
        Assert.Equal("Europe/Istanbul", schedule.GetProperty("timeZone").GetString());

        var next = body.GetProperty("nextRunAt").GetDateTimeOffset();
        var local = TimeZoneInfo.ConvertTime(next, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
        Assert.Contains(local.DayOfWeek, new[] { DayOfWeek.Monday, DayOfWeek.Friday });
        Assert.Equal(new TimeSpan(9, 30, 0), local.TimeOfDay);
        Assert.True(next > DateTimeOffset.UtcNow && next <= DateTimeOffset.UtcNow.AddDays(7));

        var job = Assert.Single(RecurringJobs());
        Assert.Equal(ScheduledScans.JobId(id), job.Id);
        Assert.Equal("30 9 * * 1,5", job.Cron);
        Assert.Equal("Europe/Istanbul", job.TimeZoneId);
        Assert.Equal(ScheduledScans.StartQueue, job.Job.Queue);
        Assert.Equal(nameof(IScheduledScanStarter.StartAsync), job.Job.Method.Name);
        Assert.Equal(id, job.Job.Args[0]);

        var project = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{id}");
        Assert.Equal("weekly", project.GetProperty("schedule").GetProperty("schedule").GetProperty("frequency").GetString());
    }

    [Fact]
    public async Task Changing_and_turning_off_the_schedule_changes_and_removes_its_job()
    {
        var id = await CreateProjectAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{id}/schedule", new { frequency = "daily" })).StatusCode);
        var daily = Assert.Single(RecurringJobs());
        Assert.Equal("0 3 * * *", daily.Cron);
        Assert.Equal("UTC", daily.TimeZoneId);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{id}/schedule", new { frequency = "monthly", dayOfMonth = 0, time = "23:15" })).StatusCode);
        Assert.Equal("15 23 L * *", Assert.Single(RecurringJobs()).Cron);

        var off = await admin.PutAsync($"/api/projects/{id}/schedule", new { frequency = "off" });
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        var body = await off.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("schedule").ValueKind);
        Assert.Empty(RecurringJobs());
    }

    [Fact]
    public async Task Deleting_the_project_removes_its_job()
    {
        var id = await CreateProjectAsync();
        var other = await CreateProjectAsync("Other");
        await admin.PutAsync($"/api/projects/{id}/schedule", new { frequency = "daily" });
        await admin.PutAsync($"/api/projects/{other}/schedule", new { frequency = "daily" });
        Assert.Equal(2, RecurringJobs().Count);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{id}")).StatusCode);

        Assert.Equal(ScheduledScans.JobId(other), Assert.Single(RecurringJobs()).Id);
    }

    [Theory]
    [InlineData("""{"frequency":"hourly"}""", "frequency")]
    [InlineData("""{}""", "frequency")]
    [InlineData("""{"frequency":"weekly"}""", "days")]
    [InlineData("""{"frequency":"weekly","days":["someday"]}""", "days")]
    [InlineData("""{"frequency":"monthly","dayOfMonth":29}""", "dayOfMonth")]
    [InlineData("""{"frequency":"monthly","dayOfMonth":-1}""", "dayOfMonth")]
    [InlineData("""{"frequency":"daily","time":"24:00"}""", "time")]
    [InlineData("""{"frequency":"daily","time":"3:00"}""", "time")]
    [InlineData("""{"frequency":"daily","timeZone":"Mars/Olympus"}""", "timeZone")]
    [InlineData("""{"frequency":"daily","timeZone":"W. Europe Standard Time"}""", "timeZone")]
    public async Task Invalid_schedules_are_refused(string json, string field)
    {
        var id = await CreateProjectAsync();

        var response = await admin.PutAsync($"/api/projects/{id}/schedule", JsonDocument.Parse(json).RootElement);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), json);
        Assert.Empty(RecurringJobs());
    }

    [Fact]
    public async Task Unknown_project_is_not_found()
    {
        var response = await admin.PutAsync($"/api/projects/{Guid.NewGuid()}/schedule", new { frequency = "daily" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Scans_started_by_someone_are_marked_manual()
    {
        var id = await CreateProjectAsync();
        var started = await admin.PostAsync($"/api/projects/{id}/scans", null);
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        Assert.Equal("manual", (await started.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("trigger").GetString());

        var scans = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{id}/scans");
        Assert.Equal("manual", scans[0].GetProperty("trigger").GetString());
    }

    private async Task<Guid> CreateProjectAsync(string name = "Example")
    {
        var response = await admin.PostAsync("/api/projects", new { name, baseUrl = "https://example.com" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private List<RecurringJobDto> RecurringJobs()
    {
        using var connection = app.Services.GetRequiredService<JobStorage>().GetConnection();
        return connection.GetRecurringJobs();
    }
}
