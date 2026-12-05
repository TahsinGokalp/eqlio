using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Alerts;

/// <summary>Alert e-mails and webhooks through the API, with a fake mail server and a local receiver.</summary>
[Collection(PostgresCollection.Name)]
public sealed partial class AlertApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string MailPassword = "smtp-pa55word-that-must-stay-hidden";
    private const string HookSecret = "hook-secret-0123456789-abcdef";

    private readonly FakeSmtpServer smtp = new();
    private readonly WebhookReceiver receiver = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await smtp.DisposeAsync();
        await receiver.DisposeAsync();
    }

    [Fact]
    public async Task A_scan_with_a_new_critical_issue_sends_an_email_and_signed_webhook_events()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["Alerts:RunJobs"] = "true",
            ["Scanner:AllowedPrivateTargets"] = "127.0.0.1",
            ["PublicUrl"] = "https://eqlio.example.org",
        });
        var admin = await app.AdminClientAsync();
        await SetMailAsync(admin);

        var site = await ProjectAsync(app, admin, "tr");
        var alerts = await admin.PutAsync($"/api/projects/{site.Id}/alerts", new
        {
            recipients = new[] { "web-team@example.org", " Web-Team@example.org ", "lead@example.org" },
            newIssues = "critical",
            scanFailed = true,
        });
        Assert.Equal(HttpStatusCode.OK, alerts.StatusCode);
        var saved = await alerts.Content.ReadFromJsonAsync<AlertsDto>();
        Assert.Equal(["web-team@example.org", "lead@example.org"], saved!.Recipients);
        Assert.True(saved.MailConfigured);

        var created = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new
        {
            url = receiver.Url,
            secret = HookSecret,
            events = new[] { "scan.completed", "issues.new", "issues.fixed", "scan.failed" },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var hook = await created.Content.ReadFromJsonAsync<HookDto>();

        // First scan: a minor issue only. Second: that one is fixed and a critical one is new.
        var first = await site.ScanAsync("/", "/about");
        site.Find(first, "/", "small", "link-name", "minor");
        await site.SaveAsync();
        var second = await site.ScanAsync("/", "/about");
        site.Find(second, "/about", "logo", "image-alt", "critical");
        site.Find(second, "/", "menu", "button-name", "serious");
        await site.SaveAsync();

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var queue = new HangfireScanAlertQueue(scope.ServiceProvider.GetRequiredService<Hangfire.IBackgroundJobClient>());
            queue.ScanFinished(second);
            queue.ScanFinished(second); // reported twice, sent once
        }

        var messages = await smtp.WaitForAsync(1, TimeSpan.FromSeconds(60));
        var requests = await receiver.WaitForAsync(r => r.Count >= 3, TimeSpan.FromSeconds(60));

        // The e-mail: in the project's language, to both recipients, with the critical issue and a link to the scan.
        var mail = Assert.Single(messages);
        Assert.Equal(["web-team@example.org", "lead@example.org"], mail.To.Mailboxes.Select(m => m.Address));
        Assert.Equal($"{site.Name}: yeni kritik sorunlar (1)", mail.Subject);
        Assert.Contains("Görsellerin alternatif metni olmalı", mail.TextBody); // the rule's Turkish name
        Assert.DoesNotContain("button-name", mail.TextBody); // serious, below the project's rule
        Assert.Contains($"https://eqlio.example.org/scans/{second}", mail.TextBody);
        Assert.Contains("<html lang=\"tr\"", mail.HtmlBody);
        Assert.Contains("<th scope=\"col\"", mail.HtmlBody);
        Assert.Equal(("alerts@example.org", MailPassword), Assert.Single(smtp.Logins.Where(l => l.User == "alerts@example.org").Take(1)));

        // The events, each signed with the secret.
        var byEvent = requests.ToDictionary(r => r.Headers["eqlio-event"]);
        Assert.Equal(["issues.fixed", "issues.new", "scan.completed"], byEvent.Keys.Order());
        foreach (var request in requests)
        {
            Assert.Equal("POST", request.Method);
            Assert.Equal("/hooks/eqlio?team=web", request.Path);
            Assert.StartsWith("application/json", request.Headers["content-type"]);
            Assert.True(WebhookSignature.Verify(HookSecret, request.Headers["eqlio-signature"], request.Body, DateTimeOffset.UtcNow));
            Assert.False(WebhookSignature.Verify("another-secret-0123456789", request.Headers["eqlio-signature"], request.Body, DateTimeOffset.UtcNow));
            using var json = JsonDocument.Parse(request.Body);
            Assert.Equal(request.Headers["eqlio-delivery"], json.RootElement.GetProperty("id").GetString());
            Assert.Equal(1, json.RootElement.GetProperty("schemaVersion").GetInt32());
            Assert.Equal(second.ToString(), json.RootElement.GetProperty("scan").GetProperty("id").GetString());
        }

        using (var newIssues = JsonDocument.Parse(byEvent["issues.new"].Body))
        {
            var issues = newIssues.RootElement.GetProperty("issues").EnumerateArray().ToList();
            Assert.Equal(["image-alt", "button-name"], issues.Select(i => i.GetProperty("ruleId").GetString()));
            Assert.Equal("critical", issues[0].GetProperty("impact").GetString());
            Assert.Equal("new", issues[0].GetProperty("change").GetString());
            Assert.Equal(2, newIssues.RootElement.GetProperty("issueCount").GetInt32());
            Assert.StartsWith("https://eqlio.example.org/issues/", issues[0].GetProperty("link").GetString());
        }

        using (var completed = JsonDocument.Parse(byEvent["scan.completed"].Body))
        {
            var scan = completed.RootElement.GetProperty("scan");
            Assert.Equal("completed", scan.GetProperty("status").GetString());
            Assert.Equal(first.ToString(), scan.GetProperty("comparedScanId").GetString());
            Assert.Equal(new[] { 2, 0, 1 }, new[] { "new", "reopened", "fixed" }.Select(k => completed.RootElement.GetProperty("changes").GetProperty(k).GetInt32()));
        }

        // The deliveries are recorded; nothing more arrives for the second report of the same scan.
        await Task.Delay(TimeSpan.FromSeconds(3));
        Assert.Single(smtp.Messages);
        Assert.Equal(3, receiver.Requests.Count);
        var deliveries = await admin.Http.GetFromJsonAsync<List<DeliveryDto>>($"/api/projects/{site.Id}/webhooks/{hook!.Id}/deliveries");
        Assert.Equal(3, deliveries!.Count);
        Assert.All(deliveries, d => Assert.Equal(("succeeded", 1, 204), (d.Status, d.Attempts, d.ResponseStatus)));

        // Neither the mail password nor the webhook secret is stored, answered or logged as it is.
        await AssertSecretsHiddenAsync(app, admin, site.Id);
    }

    [Fact]
    public async Task A_failing_receiver_is_tried_again_and_recorded()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["Scanner:AllowedPrivateTargets"] = "127.0.0.1",
        });
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "en");
        var created = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new { url = receiver.Url, secret = HookSecret, events = new[] { "scan.failed" } });
        var hook = await created.Content.ReadFromJsonAsync<HookDto>();
        var scan = await site.ScanAsync("/");
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.Scans.Where(s => s.Id == scan).ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, ScanStatus.Failed)
                .SetProperty(s => s.Problem, ScanProblem.Of(ScanProblemCode.NoPageScanned)));
        }

        receiver.Status = 503;
        var queued = new RecordingQueue();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            var deliverer = new WebhookDeliverer(
                services.GetRequiredService<EqlioDbContext>(),
                services.GetRequiredService<WebhookClient>(),
                services.GetRequiredService<SecretProtector>(),
                queued,
                TimeProvider.System,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<WebhookDeliverer>.Instance);
            var alerts = new ScanAlerts(
                services.GetRequiredService<EqlioDbContext>(),
                services.GetRequiredService<SecretProtector>(),
                services.GetRequiredService<IMailSender>(),
                queued,
                new AlertLinks(null),
                TimeProvider.System,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<ScanAlerts>.Instance);
            await alerts.SendAsync(scan, CancellationToken.None);
            var id = Assert.Single(queued.Enqueued);

            await deliverer.DeliverAsync(id, CancellationToken.None);
            Assert.Equal((id, TimeSpan.FromMinutes(1)), Assert.Single(queued.Scheduled));

            receiver.Status = 200;
            await deliverer.DeliverAsync(id, CancellationToken.None);
        }

        var deliveries = await admin.Http.GetFromJsonAsync<List<DeliveryDto>>($"/api/projects/{site.Id}/webhooks/{hook!.Id}/deliveries");
        var delivery = Assert.Single(deliveries!);
        Assert.Equal(("scan.failed", "succeeded", 2, 200), (delivery.Event, delivery.Status, delivery.Attempts, delivery.ResponseStatus));
        Assert.Equal(2, receiver.Requests.Count);
        var bodies = receiver.Requests.Select(r => r.Body).Distinct().ToList();
        using var json = JsonDocument.Parse(Assert.Single(bodies));
        Assert.Equal("noPageScanned", json.RootElement.GetProperty("scan").GetProperty("problem").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Internal_addresses_are_refused_for_webhooks_by_default()
    {
        await using var app = new EqlioApp(postgres.NewDatabase())
        {
            TestServices = services => services.AddSingleton(new Eqlio.Core.Network.ScanTargetPolicy(
                resolve: (host, _) => Task.FromResult(host == "hooks.internal.example" ? new[] { IPAddress.Parse("10.1.2.3") } : new[] { IPAddress.Parse("93.184.215.14") }))),
        };
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "en");

        foreach (var url in new[]
                 {
                     receiver.Url, "http://localhost:8080/hook", "http://10.0.0.5/hook", "http://169.254.169.254/latest/meta-data",
                     "http://[::1]/hook", "https://hooks.internal.example/eqlio",
                 })
        {
            var response = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new { url, secret = HookSecret, events = new[] { "scan.completed" } });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("url", out _), url);
        }

        var allowed = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new { url = "https://hooks.example.com/eqlio", secret = HookSecret, events = new[] { "scan.completed" } });
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        var hook = await allowed.Content.ReadFromJsonAsync<HookDto>();

        // A name that resolves to an internal address later is refused when sending, too.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.Webhooks.Where(w => w.Id == hook!.Id).ExecuteUpdateAsync(set => set.SetProperty(w => w.Url, "https://hooks.internal.example/eqlio"));
        }

        var test = await admin.PostAsync($"/api/projects/{site.Id}/webhooks/{hook!.Id}/test", null);
        var delivery = await test.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal("failed", delivery!.Status);
        Assert.Contains("Address refused", delivery.Error);
        Assert.Null(delivery.ResponseStatus);
    }

    [Fact]
    public async Task Mail_settings_check_their_input_and_send_a_test_message()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();

        var empty = await admin.Http.GetFromJsonAsync<MailDto>("/api/settings/mail");
        Assert.False(empty!.Configured);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync("/api/settings/mail/test", new { to = "me@example.org" })).StatusCode);

        var wrong = await admin.PutAsync("/api/settings/mail", new { host = "", port = 70000, security = "ssl", fromAddress = "not an address" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        using (var problem = JsonDocument.Parse(await wrong.Content.ReadAsStringAsync()))
        {
            var errors = problem.RootElement.GetProperty("errors");
            Assert.All(["host", "port", "security", "fromAddress"], key => Assert.True(errors.TryGetProperty(key, out _), key));
        }

        await SetMailAsync(admin);
        var test = await admin.PostAsync("/api/settings/mail/test", new { to = "me@example.org", language = "de" });
        var result = await test.Content.ReadFromJsonAsync<MailTestDto>();
        Assert.True(result!.Sent, result.Error);
        var message = Assert.Single(await smtp.WaitForAsync(1, TimeSpan.FromSeconds(10)));
        Assert.Equal("Eqlio: Testnachricht", message.Subject);
        Assert.Equal("Eqlio Alerts", message.From.Mailboxes.Single().Name);

        // A stored password is not sent to another server unless it is entered again.
        var moved = await admin.PutAsync("/api/settings/mail", new
        {
            host = "mail.example.net", port = smtp.Port, security = "none", userName = "alerts@example.org", fromAddress = "alerts@example.org",
        });
        Assert.Equal(HttpStatusCode.BadRequest, moved.StatusCode);
        Assert.Contains("password", await moved.Content.ReadAsStringAsync());

        // A password left out keeps the stored one.
        var kept = await admin.PutAsync("/api/settings/mail", new
        {
            host = "127.0.0.1", port = smtp.Port, security = "none", userName = "alerts@example.org", fromAddress = "alerts@example.org", fromName = "Web team",
        });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        var settings = await kept.Content.ReadFromJsonAsync<MailDto>();
        Assert.True(settings!.HasPassword);
        Assert.Equal("Web team", settings.FromName);

        // Unreachable server: the reason, without the password.
        await smtp.DisposeAsync();
        var failed = await (await admin.PostAsync("/api/settings/mail/test", new { to = "me@example.org" })).Content.ReadFromJsonAsync<MailTestDto>();
        Assert.False(failed!.Sent);
        Assert.Contains("mail server", failed.Error);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync("/api/settings/mail")).StatusCode);
        Assert.False((await admin.Http.GetFromJsonAsync<MailDto>("/api/settings/mail"))!.Configured);
        Assert.DoesNotContain(app.Logs, line => line.Contains(MailPassword, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Project_alert_rules_and_webhooks_are_validated()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Scanner:AllowedPrivateTargets"] = "127.0.0.1" });
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "en");

        var defaults = await admin.Http.GetFromJsonAsync<AlertsDto>($"/api/projects/{site.Id}/alerts");
        Assert.False(defaults!.Saved);
        Assert.False(defaults.MailConfigured);
        Assert.Empty(defaults.Recipients);

        var wrong = await admin.PutAsync($"/api/projects/{site.Id}/alerts", new { recipients = new[] { "nobody" }, newIssues = "minor", scoreDrop = 0 });
        using (var problem = JsonDocument.Parse(await wrong.Content.ReadAsStringAsync()))
        {
            var errors = problem.RootElement.GetProperty("errors");
            Assert.All(["recipients", "newIssues", "scoreDrop"], key => Assert.True(errors.TryGetProperty(key, out _), key));
        }

        var hookErrors = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new { url = "ftp://example.com/", secret = "short", events = new[] { "scan.started" } });
        using (var problem = JsonDocument.Parse(await hookErrors.Content.ReadAsStringAsync()))
        {
            var errors = problem.RootElement.GetProperty("errors");
            Assert.All(["url", "secret", "events"], key => Assert.True(errors.TryGetProperty(key, out _), key));
        }

        var created = await (await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new { url = receiver.Url, secret = HookSecret, events = new[] { "issues.new" } }))
            .Content.ReadFromJsonAsync<HookDto>();

        // Updated without the secret: kept. Turned off: a test is still sent once.
        var updated = await admin.PutAsync($"/api/projects/{site.Id}/webhooks/{created!.Id}", new { url = receiver.Url, events = new[] { "issues.new", "issues.fixed" }, enabled = false });
        var hook = await updated.Content.ReadFromJsonAsync<HookDto>();
        Assert.Equal(["issues.new", "issues.fixed"], hook!.Events);
        Assert.False(hook.Enabled);

        var ping = await (await admin.PostAsync($"/api/projects/{site.Id}/webhooks/{hook.Id}/test", null)).Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(("ping", "succeeded"), (ping!.Event, ping.Status));
        var request = Assert.Single(receiver.Requests);
        Assert.True(WebhookSignature.Verify(HookSecret, request.Headers["eqlio-signature"], request.Body, DateTimeOffset.UtcNow));

        var list = await admin.Http.GetFromJsonAsync<List<HookDto>>($"/api/projects/{site.Id}/webhooks");
        Assert.Equal("succeeded", Assert.Single(list!).LastDelivery!.Status);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{site.Id}/webhooks/{hook.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{site.Id}/webhooks/{hook.Id}/deliveries")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/alerts")).StatusCode);
    }

    private async Task SetMailAsync(TestClient admin)
    {
        var response = await admin.PutAsync("/api/settings/mail", new
        {
            host = "127.0.0.1",
            port = smtp.Port,
            security = "none",
            userName = "alerts@example.org",
            password = MailPassword,
            fromAddress = "alerts@example.org",
            fromName = "Eqlio Alerts",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AssertSecretsHiddenAsync(EqlioApp app, TestClient admin, Guid projectId)
    {
        var answers = string.Join(
            "\n",
            await admin.Http.GetStringAsync("/api/settings/mail"),
            await admin.Http.GetStringAsync($"/api/projects/{projectId}/webhooks"),
            await admin.Http.GetStringAsync($"/api/projects/{projectId}/alerts"));
        Assert.DoesNotContain(MailPassword, answers);
        Assert.DoesNotContain(HookSecret, answers);
        Assert.Contains("\"hasPassword\":true", answers);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var mail = await db.MailSettings.SingleAsync();
        var hook = await db.Webhooks.SingleAsync();
        Assert.DoesNotContain(MailPassword, mail.PasswordCipher);
        Assert.DoesNotContain(HookSecret, hook.SecretCipher);
        var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();
        Assert.Equal(MailPassword, secrets.TryUnprotect(mail.PasswordCipher!, SecretProtector.MailPassword));
        Assert.Null(secrets.TryUnprotect(mail.PasswordCipher!, SecretProtector.WebhookSecret));

        var stored = await db.Database.SqlQueryRaw<string>(
            """SELECT "PasswordCipher" AS "Value" FROM "MailSettings" UNION ALL SELECT "SecretCipher" FROM "Webhooks" UNION ALL SELECT "Payload" FROM "WebhookDeliveries" """).ToListAsync();
        Assert.DoesNotContain(stored, value => value.Contains(MailPassword, StringComparison.Ordinal) || value.Contains(HookSecret, StringComparison.Ordinal));

        Assert.DoesNotContain(app.Logs, line => line.Contains(MailPassword, StringComparison.Ordinal) || line.Contains(HookSecret, StringComparison.Ordinal));
    }

    private static async Task<SeededProject> ProjectAsync(EqlioApp app, TestClient admin, string language)
    {
        var name = $"Site {Guid.NewGuid():N}"[..13];
        var created = await admin.PostAsync("/api/projects", new { name, baseUrl = "https://example.com/", defaultLanguage = language });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return new SeededProject(app, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id, name);
    }

    private sealed class RecordingQueue : IWebhookQueue
    {
        public List<Guid> Enqueued { get; } = [];

        public List<(Guid, TimeSpan)> Scheduled { get; } = [];

        public void Enqueue(Guid deliveryId) => Enqueued.Add(deliveryId);

        public void Schedule(Guid deliveryId, TimeSpan delay) => Scheduled.Add((deliveryId, delay));
    }

    /// <summary>Stores completed scans of a project and what they found, as a worker would, compared with the scan before.</summary>
    private sealed class SeededProject(EqlioApp app, Guid id, string name)
    {
        private readonly Dictionary<string, long> issues = [];
        private readonly List<(Guid Scan, string Path, string Element, string Rule, string Impact)> findings = [];
        private readonly Dictionary<(Guid, string), long> pages = [];
        private Guid lastScan;
        private DateTimeOffset clock = DateTimeOffset.UtcNow.AddDays(-5);

        public Guid Id => id;

        public string Name => name;

        public Task<Guid> ScanAsync(params string[] paths) => ScanAtAsync(clock.AddDays(1), paths);

        /// <summary>A completed scan that finished at <paramref name="at"/>.</summary>
        public async Task<Guid> ScanAtAsync(DateTimeOffset at, params string[] paths)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            clock = at;
            var scan = new Scan
            {
                Id = Guid.CreateVersion7(),
                ProjectId = id,
                Url = "https://example.com/",
                Mode = ScanMode.Site,
                Status = ScanStatus.Completed,
                CreatedAt = clock,
                StartedAt = clock,
                FinishedAt = clock,
            };
            db.Scans.Add(scan);
            var added = paths.Select(path => (Path: path, Entity: new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + path,
                Status = ScanPageStatus.Completed,
                Viewports = ["desktop"],
            })).ToList();
            db.ScanPages.AddRange(added.Select(page => page.Entity));
            await db.SaveChangesAsync();
            foreach (var (path, entity) in added)
            {
                pages[(scan.Id, path)] = entity.Id;
            }

            lastScan = scan.Id;
            return scan.Id;
        }

        public void Find(Guid scan, string path, string element, string rule, string impact) =>
            findings.Add((scan, path, element, rule, impact));

        public async Task SaveAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            foreach (var finding in findings)
            {
                if (!issues.TryGetValue(finding.Element, out var issueId))
                {
                    var fingerprint = IssueFingerprint.Compute(finding.Rule, finding.Element, null);
                    var issue = new Issue
                    {
                        ProjectId = id,
                        Fingerprint = fingerprint.Fingerprint,
                        Signature = fingerprint.Signature,
                        RuleId = finding.Rule,
                        FirstSeenAt = clock,
                        LastSeenAt = clock,
                        LastScanId = finding.Scan,
                    };
                    db.Issues.Add(issue);
                    await db.SaveChangesAsync();
                    issues[finding.Element] = issueId = issue.Id;
                }
                else
                {
                    // Found again: the scan is the issue's last, as the worker records it.
                    await db.Issues.Where(i => i.Id == issueId).ExecuteUpdateAsync(set => set
                        .SetProperty(i => i.LastScanId, finding.Scan)
                        .SetProperty(i => i.LastSeenAt, clock));
                }

                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = finding.Scan,
                    PageId = pages[(finding.Scan, finding.Path)],
                    IssueId = issueId,
                    RuleId = finding.Rule,
                    Impact = finding.Impact,
                    Help = "Help for " + finding.Rule,
                    Viewports = ["desktop"],
                    Selector = finding.Element,
                    Tags = ["wcag2a", "wcag111"],
                });
            }

            findings.Clear();
            await db.SaveChangesAsync();
            await IssueStatusRules.FixMissingAsync(db, lastScan, ["image-alt", "button-name", "link-name"], CancellationToken.None);
            await ScanComparison.StoreAsync(db, lastScan);
        }
    }

    private sealed record IdOnly(Guid Id);

    private sealed record AlertsDto(bool MailConfigured, bool Saved, List<string> Recipients, string? NewIssues, bool ScanFailed, int? ScoreDrop);

    private sealed record HookDto(Guid Id, string Url, List<string> Events, bool Enabled, bool SecretUnreadable, DeliveryDto? LastDelivery);

    private sealed record DeliveryDto(Guid Id, string Event, Guid? ScanId, string Status, int Attempts, int? ResponseStatus, string? Error);

    private sealed record MailDto(bool Configured, string? Host, bool HasPassword, string? FromName);

    private sealed record MailTestDto(bool Sent, string? Error);
}
