using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;

namespace Eqlio.Tests.Alerts;

/// <summary>The weekly digest with fixed scans around a due time, a fixed clock and a fake mail server.</summary>
public sealed partial class AlertApiTests
{
    [Fact]
    public async Task The_weekly_digest_counts_the_week_per_user_and_skips_quiet_weeks()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["PublicUrl"] = "https://eqlio.example.org" });
        var admin = await app.AdminClientAsync();
        await SetMailAsync(admin);
        var schedule = await admin.PutAsync("/api/settings/digest", new { day = "monday", time = "09:00", timeZone = "Europe/Istanbul" });
        Assert.Equal(HttpStatusCode.OK, schedule.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/settings/digest", new { day = "someday", time = "25:00", timeZone = "Mars/Base" })).StatusCode);

        // The next due time after now: Monday 09:00 in Istanbul is 06:00 UTC.
        var due = new DigestSchedule { Day = "monday", Time = "09:00", TimeZone = "Europe/Istanbul" }.LastDueAt(DateTimeOffset.UtcNow.AddDays(7))!.Value;
        Assert.Equal(DayOfWeek.Monday, due.UtcDateTime.DayOfWeek);
        Assert.Equal(6, due.UtcDateTime.Hour);

        // Project A: before the week a critical and a minor issue; during it the minor one is fixed and three are new.
        var a = await ProjectAsync(app, admin, "en");
        var before = await a.ScanAtAsync(due.AddDays(-10), "/", "/about");
        a.Find(before, "/", "old-logo", "image-alt", "critical");
        a.Find(before, "/", "small", "link-name", "minor");
        await a.SaveAsync();
        var week1 = await a.ScanAtAsync(due.AddDays(-5), "/", "/about");
        a.Find(week1, "/", "old-logo", "image-alt", "critical");
        a.Find(week1, "/about", "hero", "image-alt", "critical");
        a.Find(week1, "/", "menu", "button-name", "serious");
        await a.SaveAsync();
        var week2 = await a.ScanAtAsync(due.AddDays(-2), "/", "/about");
        a.Find(week2, "/", "old-logo", "image-alt", "critical");
        a.Find(week2, "/about", "hero", "image-alt", "critical");
        a.Find(week2, "/", "menu", "button-name", "serious");
        a.Find(week2, "/", "footer", "link-name", "minor");
        await a.SaveAsync();

        // Project B: one new critical issue on two pages and a failed scan; a failed scan after the due time is next week's.
        var b = await ProjectAsync(app, admin, "en");
        var bBefore = await b.ScanAtAsync(due.AddDays(-9), "/");
        b.Find(bBefore, "/", "b-old", "button-name", "serious");
        await b.SaveAsync();
        var bWeek = await b.ScanAtAsync(due.AddDays(-3), "/", "/x");
        b.Find(bWeek, "/", "b-old", "button-name", "serious");
        b.Find(bWeek, "/", "b-new", "image-alt", "critical");
        b.Find(bWeek, "/x", "b-new", "image-alt", "critical");
        await b.SaveAsync();

        // Project C: nothing during the week.
        var c = await ProjectAsync(app, admin, "en");
        var cBefore = await c.ScanAtAsync(due.AddDays(-20), "/");
        c.Find(cBefore, "/", "c-old", "image-alt", "critical");
        await c.SaveAsync();

        Guid adminId, quietId, alwaysId;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            db.Scans.Add(FailedScan(b.Id, due.AddDays(-1), "The site did not answer."));
            db.Scans.Add(FailedScan(b.Id, due.AddMinutes(1), "Too late for this week."));
            var adminUser = await db.Users.SingleAsync(u => u.Email == EqlioApp.AdminEmail);
            adminUser.WeeklyDigest = true;
            adminId = adminUser.Id;
            var quiet = User("quiet@example.org", UserRole.Member, digest: true, projects: [c.Id]);
            var always = User("always@example.org", UserRole.Viewer, digest: true, projects: [c.Id], whenQuiet: true, language: "tr");
            db.Users.AddRange(
                quiet,
                always,
                User("off@example.org", UserRole.Member, digest: false),
                User("disabled@example.org", UserRole.Member, digest: true, disabled: true));
            await db.SaveChangesAsync();
            (quietId, alwaysId) = (quiet.Id, always.Id);

            await db.Issues.Where(i => i.ProjectId == a.Id && i.LastScanId != null && db.ScanIssues.Any(o => o.IssueId == i.Id && o.Selector == "hero"))
                .ExecuteUpdateAsync(set => set.SetProperty(i => i.AssigneeId, adminId));
            await db.Issues.Where(i => i.ProjectId == c.Id).ExecuteUpdateAsync(set => set.SetProperty(i => i.AssigneeId, alwaysId));
        }

        // Before the due time nothing is sent; just after it, once.
        Assert.Equal(0, await RunDigestAsync(app, due.AddMinutes(-3)));
        Assert.Equal(2, await RunDigestAsync(app, due.AddMinutes(2)));
        Assert.Equal(0, await RunDigestAsync(app, due.AddMinutes(7)));
        var messages = await smtp.WaitForAsync(2, TimeSpan.FromSeconds(10));
        Assert.Equal(2, messages.Count);

        // The administrator's digest: every project, the week's counts and the most important new issues.
        var mail = messages.Single(m => m.To.Mailboxes.Single().Address == EqlioApp.AdminEmail);
        Assert.Equal("Eqlio weekly digest: 4 new and 1 fixed issues", mail.Subject);
        var text = mail.TextBody!;
        Assert.Matches($@"- {a.Name} \| Score: \d+ → \d+ \(down \d+\) \| New issues: 3 \| Fixed issues: 1 \| Failed scans: 0", text);
        Assert.Matches($@"- {b.Name} \| Score: \d+ → \d+ \(down \d+\) \| New issues: 1 \| Fixed issues: 0 \| Failed scans: 1", text);
        Assert.Contains($"- {c.Name} | Score: No completed scan this week | New issues: 0 | Fixed issues: 0 | Failed scans: 0", text);
        var top = text[text.IndexOf("Most important new issues", StringComparison.Ordinal)..text.IndexOf("Failed scans (1)", StringComparison.Ordinal)];
        Assert.Equal(
            [
                $"- Help for image-alt | Project: {b.Name} | Severity: Critical | Pages: 2",
                $"- Help for image-alt | Project: {a.Name} | Severity: Critical | Pages: 1",
                $"- Help for button-name | Project: {a.Name} | Severity: Serious | Pages: 1",
            ],
            top.Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal)));
        Assert.Contains("The site did not answer.", text);
        Assert.DoesNotContain("Too late for this week.", text);
        Assert.Contains("Open issues assigned to you (1)", text);
        Assert.Contains("<html lang=\"en\"", mail.HtmlBody);
        Assert.Contains("https://eqlio.example.org/unsubscribe#", text);
        Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);

        // The viewer limited to the quiet project asked for the digest anyway: in Turkish, with their assigned issue.
        var quietMail = messages.Single(m => m.To.Mailboxes.Single().Address == "always@example.org");
        Assert.Equal("Eqlio haftalık özeti: değişiklik yok", quietMail.Subject);
        Assert.Contains("Bu hafta projelerinizde bir değişiklik olmadı", quietMail.TextBody);
        Assert.Contains("Size atanan açık sorunlar (1)", quietMail.TextBody);
        Assert.DoesNotContain(a.Name, quietMail.TextBody);

        // One-click unsubscribing without a session turns off the digest of the link's user only.
        var anonymous = app.NewClient();
        var adminLink = OneClickLink(mail);
        Assert.Equal(HttpStatusCode.NoContent, (await anonymous.Http.PostAsync(adminLink, new StringContent("List-Unsubscribe=One-Click"))).StatusCode);
        var token = Uri.UnescapeDataString(adminLink[(adminLink.IndexOf("token=", StringComparison.Ordinal) + 6)..]);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.Http.PostAsync("/api/digest/unsubscribe?token=" + Uri.EscapeDataString(token[..^4] + "AAAA"), null)).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();

            // A token for another purpose, or a user id alone, is not accepted.
            var wrongPurpose = secrets.Protect(quietId.ToString("N"), SecretProtector.MailPassword);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.Http.PostAsJsonAsync("/api/digest/unsubscribe", new { token = wrongPurpose })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.Http.PostAsJsonAsync("/api/digest/unsubscribe", new { token = quietId.ToString("N") })).StatusCode);

            var digests = await db.Users.AsNoTracking().Where(u => u.WeeklyDigest).Select(u => u.Email).OrderBy(e => e).ToListAsync();
            Assert.Equal(["always@example.org", "disabled@example.org", "quiet@example.org"], digests);

            // The web page posts the token from the link's fragment.
            var pageToken = quietMail.TextBody!.Split("/unsubscribe#")[1].Split('\n')[0].Trim();
            Assert.Equal(HttpStatusCode.NoContent, (await anonymous.Http.PostAsJsonAsync("/api/digest/unsubscribe", new { token = pageToken })).StatusCode);
            Assert.False(await db.Users.AsNoTracking().Where(u => u.Id == alwaysId).Select(u => u.WeeklyDigest).SingleAsync());
            Assert.True(await db.Users.AsNoTracking().Where(u => u.Id == quietId).Select(u => u.WeeklyDigest).SingleAsync());
        }
    }

    [Fact]
    public async Task Notification_settings_carry_the_digest_and_hide_it_without_a_mail_server()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "en");

        var settings = await admin.Http.GetFromJsonAsync<NotificationsDto>("/api/account/notifications");
        Assert.False(settings!.Digest);
        Assert.False(settings.MailConfigured);
        Assert.Equal(("monday", "08:00", "UTC"), (settings.Schedule.Day, settings.Schedule.Time, settings.Schedule.TimeZone));

        var saved = await admin.PutAsync("/api/account/notifications", new { issues = true, digest = true, digestWhenQuiet = true, digestProjects = new[] { site.Id, site.Id } });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var dto = await saved.Content.ReadFromJsonAsync<NotificationsDto>();
        Assert.True(dto!.Digest);
        Assert.True(dto.DigestWhenQuiet);
        Assert.Equal([site.Id], dto.DigestProjects);

        var unknown = await admin.PutAsync("/api/account/notifications", new { issues = true, digestProjects = new[] { Guid.NewGuid() } });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        // Leaving the digest fields out keeps them; a deleted project drops out of the choice.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/account/notifications", new { issues = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{site.Id}")).StatusCode);
        settings = await admin.Http.GetFromJsonAsync<NotificationsDto>("/api/account/notifications");
        Assert.True(settings!.Digest);
        Assert.Empty(settings.DigestProjects);

        await SetMailAsync(admin);
        Assert.True((await admin.Http.GetFromJsonAsync<NotificationsDto>("/api/account/notifications"))!.MailConfigured);
    }

    private static async Task<int> RunDigestAsync(EqlioApp app, DateTimeOffset now)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var digests = new WeeklyDigests(
            services.GetRequiredService<EqlioDbContext>(),
            services.GetRequiredService<SecretProtector>(),
            services.GetRequiredService<IMailSender>(),
            services.GetRequiredService<DigestUnsubscribe>(),
            services.GetRequiredService<AlertLinks>(),
            new FixedClock(now),
            NullLogger<WeeklyDigests>.Instance);
        return await digests.RunAsync(CancellationToken.None);
    }

    private static string OneClickLink(MimeMessage mail)
    {
        var header = mail.Headers["List-Unsubscribe"]!;
        Assert.StartsWith("<https://eqlio.example.org/api/digest/unsubscribe?token=", header);
        return new Uri(header.Trim('<', '>')).PathAndQuery;
    }

    private static Scan FailedScan(Guid projectId, DateTimeOffset at, string error) => new()
    {
        Id = Guid.CreateVersion7(),
        ProjectId = projectId,
        Url = "https://example.com/",
        Mode = ScanMode.Site,
        Status = ScanStatus.Failed,
        Error = error,
        CreatedAt = at.AddMinutes(-1),
        StartedAt = at.AddMinutes(-1),
        FinishedAt = at,
    };

    [Fact]
    public async Task The_weekly_digest_leaves_out_the_projects_of_teams_the_user_is_not_in()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        await SetMailAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/settings/digest", new { day = "monday", time = "09:00", timeZone = "UTC" })).StatusCode);
        var due = new DigestSchedule { Day = "monday", Time = "09:00", TimeZone = "UTC" }.LastDueAt(DateTimeOffset.UtcNow.AddDays(7))!.Value;

        var hidden = await ProjectAsync(app, admin, "en");
        var hiddenScan = await hidden.ScanAtAsync(due.AddDays(-2), "/");
        hidden.Find(hiddenScan, "/", "secret", "image-alt", "critical");
        await hidden.SaveAsync();
        var general = await ProjectAsync(app, admin, "en");
        var generalScan = await general.ScanAtAsync(due.AddDays(-2), "/");
        general.Find(generalScan, "/", "logo", "image-alt", "critical");
        await general.SaveAsync();

        var team = await (await admin.PostAsync("/api/teams", new { name = "Law" })).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var moved = await admin.PutAsync($"/api/projects/{hidden.Id}", new { name = hidden.Name, baseUrl = "https://example.com/", team = team.GetProperty("id").GetString() });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            // One asks for every project, the other chose the hidden one by its id before it moved into the team.
            db.Users.AddRange(
                User("everything@example.org", UserRole.Member, digest: true, whenQuiet: true),
                User("chosen@example.org", UserRole.Member, digest: true, projects: [hidden.Id, general.Id], whenQuiet: true));
            await db.SaveChangesAsync();
        }

        Assert.Equal(2, await RunDigestAsync(app, due.AddMinutes(2)));
        var messages = await smtp.WaitForAsync(2, TimeSpan.FromSeconds(10));
        foreach (var message in messages)
        {
            Assert.Contains(general.Name, message.TextBody);
            Assert.DoesNotContain(hidden.Name, message.TextBody);
            Assert.DoesNotContain(hidden.Name, message.HtmlBody);
        }
    }

    private static EqlioUser User(
        string email, UserRole role, bool digest, List<Guid>? projects = null, bool whenQuiet = false, string? language = null, bool disabled = false) => new()
    {
        Id = Guid.CreateVersion7(),
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        SecurityStamp = Guid.NewGuid().ToString(),
        CreatedAt = DateTimeOffset.UtcNow,
        Role = role,
        WeeklyDigest = digest,
        DigestWhenQuiet = whenQuiet,
        DigestProjects = projects ?? [],
        MailLanguage = language,
        DisabledAt = disabled ? DateTimeOffset.UtcNow : null,
    };

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed record ScheduleDto(string Day, string Time, string TimeZone);

    private sealed record NotificationsDto(
        bool Issues, string Language, bool Digest, bool DigestWhenQuiet, List<Guid> DigestProjects, bool MailConfigured, ScheduleDto Schedule);
}
