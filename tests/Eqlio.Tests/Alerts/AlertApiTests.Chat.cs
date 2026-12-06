using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Alerts;

/// <summary>Slack, Microsoft Teams and Discord channels through the API, with a local receiver standing in for the service.</summary>
public sealed partial class AlertApiTests
{
    [Fact]
    public async Task Chat_channels_get_messages_in_their_format_and_the_project_language_and_keep_their_address_secret()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["Alerts:RunJobs"] = "true",
            ["Scanner:AllowedPrivateTargets"] = "127.0.0.1",
            ["PublicUrl"] = "https://eqlio.example.org",
        });
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "de");

        // The address is the channel's secret; the receiver's path stands for the token a service puts in it.
        var token = "T000/B000/" + Guid.NewGuid().ToString("N");
        var hooks = new Dictionary<string, ChatHookDto>();
        foreach (var kind in new[] { "slack", "teams", "discord" })
        {
            var created = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", new
            {
                kind,
                url = $"{receiver.Url}&kind={kind}&token={token}",
                events = new[] { "issues.new", "scan.failed" },
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var hook = (await created.Content.ReadFromJsonAsync<ChatHookDto>())!;
            Assert.Equal(kind, hook.Kind);
            Assert.Equal($"http://127.0.0.1:{new Uri(receiver.Url).Port}/…", hook.Url);
            hooks[kind] = hook;
        }

        // A test message for each, in the project's language.
        foreach (var (kind, hook) in hooks)
        {
            var test = await admin.PostAsync($"/api/projects/{site.Id}/webhooks/{hook.Id}/test", null);
            var delivery = await test.Content.ReadFromJsonAsync<DeliveryDto>();
            Assert.Equal(("succeeded", "ping"), (delivery!.Status, delivery.Event));
        }

        var tests = await receiver.WaitForAsync(r => r.Count >= 3, TimeSpan.FromSeconds(30));
        foreach (var request in tests)
        {
            Assert.Contains(token, request.Path);
            Assert.False(request.Headers.ContainsKey("eqlio-signature"));
            Assert.Contains("Testnachricht von Eqlio", request.Body);
        }

        // A scan with new issues sends one message to each channel.
        var first = await site.ScanAsync("/", "/about");
        site.Find(first, "/", "small", "link-name", "minor");
        await site.SaveAsync();
        var second = await site.ScanAsync("/", "/about");
        site.Find(second, "/about", "logo", "image-alt", "critical");
        site.Find(second, "/", "menu", "button-name", "serious");
        await site.SaveAsync();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            new HangfireScanAlertQueue(scope.ServiceProvider.GetRequiredService<Hangfire.IBackgroundJobClient>()).ScanFinished(second);
        }

        var requests = await receiver.WaitForAsync(r => r.Count >= 6, TimeSpan.FromSeconds(60));
        var messages = requests.Skip(3).ToDictionary(r => r.Path.Contains("kind=slack") ? "slack" : r.Path.Contains("kind=teams") ? "teams" : "discord");
        Assert.Equal(["discord", "slack", "teams"], messages.Keys.Order());

        var scanLink = $"https://eqlio.example.org/scans/{second}";
        using (var slack = JsonDocument.Parse(messages["slack"].Body))
        {
            Assert.Equal($"{site.Name}: neue Probleme (2)", slack.RootElement.GetProperty("text").GetString());
            var blocks = slack.RootElement.GetProperty("blocks").EnumerateArray().ToList();
            Assert.Equal("header", blocks[0].GetProperty("type").GetString());
            var all = messages["slack"].Body;
            Assert.Contains("Kritisch: 1, Schwerwiegend: 1", all);
            Assert.Contains("Behobene Probleme", all);
            Assert.Contains($"<{scanLink}|Prüfung in Eqlio öffnen>", all);
        }

        using (var teams = JsonDocument.Parse(messages["teams"].Body))
        {
            Assert.Equal("message", teams.RootElement.GetProperty("type").GetString());
            var card = teams.RootElement.GetProperty("attachments")[0].GetProperty("content");
            Assert.Equal("AdaptiveCard", card.GetProperty("type").GetString());
            Assert.Equal("de", card.GetProperty("lang").GetString());
            Assert.Equal($"{site.Name}: neue Probleme (2)", card.GetProperty("body")[0].GetProperty("text").GetString());
            var facts = card.GetProperty("body").EnumerateArray().First(b => b.GetProperty("type").GetString() == "FactSet")
                .GetProperty("facts").EnumerateArray().ToDictionary(f => f.GetProperty("title").GetString()!, f => f.GetProperty("value").GetString());
            Assert.Equal(site.Name, facts["Projekt"]);
            Assert.Equal("2", facts["Neue Probleme"]);
            Assert.Equal("1", facts["Behobene Probleme"]);
            Assert.Equal("Kritisch: 1, Schwerwiegend: 1", facts["Neue Probleme nach Schweregrad"]);
            Assert.Equal(scanLink, card.GetProperty("actions")[0].GetProperty("url").GetString());
        }

        using (var discord = JsonDocument.Parse(messages["discord"].Body))
        {
            var embed = discord.RootElement.GetProperty("embeds")[0];
            Assert.Equal($"{site.Name}: neue Probleme (2)", embed.GetProperty("title").GetString());
            Assert.Equal(scanLink, embed.GetProperty("url").GetString());
            Assert.Equal(0, discord.RootElement.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
            var fields = embed.GetProperty("fields").EnumerateArray().ToDictionary(f => f.GetProperty("name").GetString()!, f => f.GetProperty("value").GetString());
            Assert.Equal("2", fields["Neue Probleme"]);
        }

        // Deliveries are recorded as for any webhook.
        var deliveries = await admin.Http.GetFromJsonAsync<List<DeliveryDto>>($"/api/projects/{site.Id}/webhooks/{hooks["teams"].Id}/deliveries");
        Assert.Equal(["issues.new", "ping"], deliveries!.Select(d => d.Event));
        Assert.All(deliveries!, d => Assert.Equal("succeeded", d.Status));

        // Changing the events keeps the stored address; the address is never answered, stored or logged as it is.
        var changed = await admin.PutAsync($"/api/projects/{site.Id}/webhooks/{hooks["slack"].Id}", new { events = new[] { "scan.completed" }, enabled = true });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var list = await admin.Http.GetStringAsync($"/api/projects/{site.Id}/webhooks");
        Assert.DoesNotContain(token, list);
        Assert.Contains("\"kind\":\"slack\"", list);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();
            var stored = await db.Webhooks.Where(w => w.ProjectId == site.Id).ToListAsync();
            Assert.Equal(3, stored.Count);
            Assert.All(stored, hook =>
            {
                Assert.DoesNotContain(token, hook.Url);
                Assert.DoesNotContain(token, hook.UrlCipher);
                Assert.Contains(token, secrets.TryUnprotect(hook.UrlCipher!, SecretProtector.ChatWebhookUrl));
                Assert.Null(secrets.TryUnprotect(hook.UrlCipher!, SecretProtector.WebhookSecret));
            });
            var events = await db.SecurityEvents.Select(e => e.Detail).ToListAsync();
            Assert.DoesNotContain(events, detail => detail != null && detail.Contains(token, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(app.Logs, line => line.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Chat_channel_addresses_must_be_on_the_service_domains()
    {
        await using var app = new EqlioApp(postgres.NewDatabase())
        {
            TestServices = services => services.AddSingleton(new Eqlio.Core.Network.ScanTargetPolicy(
                resolve: (host, _) => Task.FromResult(new[] { IPAddress.Parse("93.184.215.14") }))),
        };
        var admin = await app.AdminClientAsync();
        var site = await ProjectAsync(app, admin, "en");

        async Task<JsonElement?> Errors(object body)
        {
            var response = await admin.PostAsync($"/api/projects/{site.Id}/webhooks", body);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                return null;
            }

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return problem.RootElement.GetProperty("errors").Clone();
        }

        var events = new[] { "issues.new" };
        foreach (var (kind, url) in new[]
                 {
                     ("slack", "https://example.com/services/T0/B0/x"),
                     ("slack", "https://hooks.slack.com.example.com/services/T0/B0/x"),
                     ("slack", "http://hooks.slack.com/services/T0/B0/x"),
                     ("slack", "https://hooks.slack.com/other/T0"),
                     ("discord", "https://discord.com/channels/1/2"),
                     ("discord", "https://hooks.slack.com/services/T0/B0/x"),
                     ("teams", "https://evil-logic.azure.com.example.org/workflows/1"),
                     ("teams", "https://logic.azure.com/workflows/1"),
                     ("teams", "https://outlook.office.com/webhook/1"),
                 })
        {
            var errors = await Errors(new { kind, url, events });
            Assert.True(errors?.TryGetProperty("url", out _), $"{kind} {url}");
        }

        Assert.Null(await Errors(new { kind = "slack", url = "https://hooks.slack.com/services/T0/B0/abc", events }));
        Assert.Null(await Errors(new { kind = "discord", url = "https://discord.com/api/webhooks/1/abc", events }));
        Assert.Null(await Errors(new { kind = "teams", url = "https://prod-12.westeurope.logic.azure.com:443/workflows/1/triggers/manual/paths/invoke?sig=abc", events }));

        // A chat channel has no secret, an unknown kind is refused, and the kind does not change.
        Assert.True((await Errors(new { kind = "slack", url = "https://hooks.slack.com/services/T0/B0/abc", secret = "0123456789abcdef0", events }))?.TryGetProperty("secret", out _));
        Assert.True((await Errors(new { kind = "irc", url = "https://hooks.slack.com/services/T0/B0/abc", events }))?.TryGetProperty("kind", out _));
        var hooks = await admin.Http.GetFromJsonAsync<List<ChatHookDto>>($"/api/projects/{site.Id}/webhooks");
        var slack = hooks!.First(h => h.Kind == "slack");
        Assert.Equal("https://hooks.slack.com/…", slack.Url);
        var change = await admin.PutAsync($"/api/projects/{site.Id}/webhooks/{slack.Id}", new { kind = "discord", events });
        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);

        // An address stored before the rules changed is checked again when sending.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();
            var cipher = secrets.Protect("https://example.com/services/x", SecretProtector.ChatWebhookUrl);
            await db.Webhooks.Where(w => w.Id == slack.Id).ExecuteUpdateAsync(set => set.SetProperty(w => w.UrlCipher, cipher));
        }

        var test = await admin.PostAsync($"/api/projects/{site.Id}/webhooks/{slack.Id}/test", null);
        var delivery = await test.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal("failed", delivery!.Status);
        Assert.Contains("not an address of Slack", delivery.Error);
    }

    private sealed record ChatHookDto(Guid Id, string Kind, string Url, List<string> Events, bool Enabled, bool SecretUnreadable);
}
