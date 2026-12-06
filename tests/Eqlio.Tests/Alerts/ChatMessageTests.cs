using System.Text.Json;
using Eqlio.Core.Alerts;
using Eqlio.Core.Network;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;

namespace Eqlio.Tests.Alerts;

/// <summary>The messages sent to Slack, Microsoft Teams and Discord, and the addresses they may be sent to.</summary>
public sealed class ChatMessageTests
{
    [Theory]
    [InlineData("en", "Example <shop> @everyone: new issues (3)", "New issues by severity", "Critical: 2, Serious: 1", "Images must have alternative text", "Open the scan in Eqlio")]
    [InlineData("tr", "Example <shop> @everyone: yeni sorunlar (3)", "Önem derecesine göre yeni sorunlar", "Kritik: 2, Ciddi: 1", "Görsellerin alternatif metni olmalı", "Taramayı Eqlio'da aç")]
    [InlineData("de", "Example <shop> @everyone: neue Probleme (3)", "Neue Probleme nach Schweregrad", "Kritisch: 2, Schwerwiegend: 1", "Abbildungen müssen einen Alternativtext besitzen", "Prüfung in Eqlio öffnen")]
    [InlineData("fr", "Example <shop> @everyone : nouveaux problèmes (3)", "Nouveaux problèmes par gravité", "Critique: 2, Grave: 1", "Les images doivent avoir une alternative textuelle", "Ouvrir l'analyse dans Eqlio")]
    [InlineData("es", "Example <shop> @everyone: problemas nuevos (3)", "Problemas nuevos por gravedad", "Crítico: 2, Grave: 1", "Las imágenes deben tener texto alternativo", "Abrir el análisis en Eqlio")]
    [InlineData("it", "Example <shop> @everyone: nuovi problemi (3)", "Nuovi problemi per gravità", "Critico: 2, Grave: 1", "Le immagini devono avere un testo alternativo", "Apri la scansione in Eqlio")]
    [InlineData("pl", "Example <shop> @everyone: nowe problemy (3)", "Nowe problemy według wagi", "Krytyczny: 2, Poważny: 1", "Obrazy muszą mieć tekst alternatywny", "Otwórz skanowanie w Eqlio")]
    [InlineData("pt", "Example <shop> @everyone: problemas novos (3)", "Problemas novos por gravidade", "Crítico: 2, Grave: 1", "As imagens devem ter texto alternativo", "Abrir a análise no Eqlio")]
    [InlineData("nl", "Example <shop> @everyone: nieuwe problemen (3)", "Nieuwe problemen per ernst", "Kritiek: 2, Ernstig: 1", "Afbeeldingen moeten een tekstalternatief hebben", "Open de scan in Eqlio")]
    public void The_new_issues_message_is_in_the_projects_language_in_each_format(
        string language, string title, string severitiesName, string severities, string rule, string open)
    {
        var facts = Facts(language);
        var link = $"https://eqlio.example.org/scans/{facts.Scan.Id}";
        var content = ChatMessages.ContentForScan(WebhookEvents.IssuesNew, facts, "https://eqlio.example.org/");
        Assert.Equal(title, content.Title);
        Assert.Equal(language, content.Language);
        Assert.Contains((severitiesName, severities.Replace(": ", ReportColon(language))), content.Facts);
        Assert.Contains(content.List, line => line.StartsWith(rule, StringComparison.Ordinal));
        Assert.Equal((open, link), content.Link);

        // Slack: a header block, fields, the list and a link; text people entered cannot add a link or a mention.
        using (var slack = JsonDocument.Parse(ChatMessages.Format(WebhookKind.Slack, content)))
        {
            var root = slack.RootElement;
            Assert.Equal(title, root.GetProperty("text").GetString());
            var blocks = root.GetProperty("blocks").EnumerateArray().ToList();
            Assert.Equal("header", blocks[0].GetProperty("type").GetString());
            Assert.Equal("plain_text", blocks[0].GetProperty("text").GetProperty("type").GetString());
            var markdown = string.Join("\n", blocks.Skip(1).SelectMany(Texts));
            Assert.Contains("Example &lt;shop&gt; @everyone", markdown);
            Assert.DoesNotContain("<shop>", markdown);
            Assert.Contains($"<{link}|{open}>", markdown);
            Assert.Contains(rule, markdown);
        }

        // Teams: an Adaptive Card in the project's language with facts and a button.
        using (var teams = JsonDocument.Parse(ChatMessages.Format(WebhookKind.Teams, content)))
        {
            var attachment = teams.RootElement.GetProperty("attachments")[0];
            Assert.Equal("application/vnd.microsoft.card.adaptive", attachment.GetProperty("contentType").GetString());
            var card = attachment.GetProperty("content");
            Assert.Equal(("AdaptiveCard", "1.4", language), (card.GetProperty("type").GetString(), card.GetProperty("version").GetString(), card.GetProperty("lang").GetString()));
            Assert.Equal(title, card.GetProperty("body")[0].GetProperty("text").GetString());
            Assert.Equal("heading", card.GetProperty("body")[0].GetProperty("style").GetString());
            var action = card.GetProperty("actions")[0];
            Assert.Equal(("Action.OpenUrl", open, link), (action.GetProperty("type").GetString(), action.GetProperty("title").GetString(), action.GetProperty("url").GetString()));
        }

        // Discord: one embed, no mentions allowed, Markdown in entered text escaped.
        using (var discord = JsonDocument.Parse(ChatMessages.Format(WebhookKind.Discord, content)))
        {
            var root = discord.RootElement;
            Assert.Equal(0, root.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
            Assert.False(root.TryGetProperty("content", out _));
            var embed = root.GetProperty("embeds")[0];
            Assert.Equal(title, embed.GetProperty("title").GetString());
            Assert.Equal(link, embed.GetProperty("url").GetString());
            Assert.Contains($"[{open.Replace("(", "\\(")}]({link})", embed.GetProperty("description").GetString());
            Assert.Contains(embed.GetProperty("fields").EnumerateArray(), f => f.GetProperty("name").GetString() == severitiesName);
        }
    }

    [Fact]
    public void Other_events_say_what_happened()
    {
        var facts = Facts("en");
        var completed = ChatMessages.ContentForScan(WebhookEvents.ScanCompleted, facts, null);
        Assert.Equal("Example <shop> @everyone: scan completed", completed.Title);
        Assert.Null(completed.Link);
        Assert.Null(completed.ListHeading);
        Assert.Contains(("Score", "80 (before: 90)"), completed.Facts);
        Assert.Contains(("Fixed issues", "1"), completed.Facts);

        var fixedIssues = ChatMessages.ContentForScan(WebhookEvents.IssuesFixed, facts, null);
        Assert.Equal("Example <shop> @everyone: fixed issues (1)", fixedIssues.Title);
        Assert.Equal("Fixed issues", fixedIssues.ListHeading);

        var failed = facts with { Scan = new Scan { Url = "https://example.com/", Status = ScanStatus.Failed, Problem = ScanProblem.Of(ScanProblemCode.NoPageScanned) }, Score = null };
        var failedContent = ChatMessages.ContentForScan(WebhookEvents.ScanFailed, failed, null);
        Assert.Equal("Example <shop> @everyone: scan failed", failedContent.Title);
        Assert.Contains(failedContent.Facts, pair => pair.Name == "Why it failed" && pair.Value.Length > 0);

        // The first scan has nothing to compare with.
        var first = facts with { Scan = new Scan { Url = "https://example.com/", Status = ScanStatus.Completed }, NewIssues = [], FixedIssues = [], PreviousScore = null };
        Assert.Contains(("New issues", "No earlier scan to compare with"), ChatMessages.ContentForScan(WebhookEvents.ScanCompleted, first, null).Facts);

        // More issues than are listed are counted.
        var many = facts with { NewIssues = [.. Enumerable.Range(1, 8).Select(i => new AlertIssue(i, "image-alt", "critical", "Images must have alternative text", ScanChangeKind.New, 1))] };
        var manyContent = ChatMessages.ContentForScan(WebhookEvents.IssuesNew, many, null);
        Assert.Equal(ChatMessages.MaxListedIssues, manyContent.List.Count);
        Assert.Equal("And 3 more.", manyContent.More);
    }

    [Theory]
    [InlineData("en", "Example <shop> @everyone: test message from Eqlio")]
    [InlineData("tr", "Example <shop> @everyone: Eqlio'dan deneme iletisi")]
    [InlineData("de", "Example <shop> @everyone: Testnachricht von Eqlio")]
    [InlineData("fr", "Example <shop> @everyone : message de test d'Eqlio")]
    [InlineData("es", "Example <shop> @everyone: mensaje de prueba de Eqlio")]
    [InlineData("it", "Example <shop> @everyone: messaggio di prova di Eqlio")]
    [InlineData("pl", "Example <shop> @everyone: wiadomość testowa z Eqlio")]
    [InlineData("pt", "Example <shop> @everyone: mensagem de teste do Eqlio")]
    [InlineData("nl", "Example <shop> @everyone: testbericht van Eqlio")]
    public void The_test_message_is_in_the_projects_language(string language, string title)
    {
        var project = Project(language);
        Assert.Equal(title, ChatMessages.ContentForPing(project).Title);
        foreach (var kind in new[] { WebhookKind.Slack, WebhookKind.Teams, WebhookKind.Discord })
        {
            using var json = JsonDocument.Parse(ChatMessages.ForPing(kind, project));
            Assert.Equal(JsonValueKind.Object, json.RootElement.ValueKind);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => ChatMessages.ForPing(WebhookKind.Webhook, project));
    }

    [Theory]
    [InlineData(WebhookKind.Slack, "https://hooks.slack.com/services/T0/B0/abc", true)]
    [InlineData(WebhookKind.Slack, "https://HOOKS.SLACK.COM/services/T0/B0/abc", true)]
    [InlineData(WebhookKind.Slack, "https://hooks.slack.com/apps/T0", false)]
    [InlineData(WebhookKind.Slack, "http://hooks.slack.com/services/T0/B0/abc", false)]
    [InlineData(WebhookKind.Slack, "https://hooks.slack.com:8443/services/T0/B0/abc", false)]
    [InlineData(WebhookKind.Slack, "https://hooks.slack.com.example.org/services/T0", false)]
    [InlineData(WebhookKind.Slack, "https://example.org/services/T0", false)]
    [InlineData(WebhookKind.Discord, "https://discord.com/api/webhooks/1/abc", true)]
    [InlineData(WebhookKind.Discord, "https://discordapp.com/api/webhooks/1/abc", true)]
    [InlineData(WebhookKind.Discord, "https://discord.com/channels/1", false)]
    [InlineData(WebhookKind.Discord, "https://evil.discord.com.example.org/api/webhooks/1", false)]
    [InlineData(WebhookKind.Teams, "https://prod-01.westeurope.logic.azure.com/workflows/1/triggers/manual/paths/invoke?sig=x", true)]
    [InlineData(WebhookKind.Teams, "https://default1.environment.api.powerplatform.com/powerautomate/automations/direct/workflows/1", true)]
    [InlineData(WebhookKind.Teams, "https://contoso.webhook.office.com/webhookb2/1", true)]
    [InlineData(WebhookKind.Teams, "https://logic.azure.com/workflows/1", false)]
    [InlineData(WebhookKind.Teams, "https://xlogic.azure.com/workflows/1", false)]
    [InlineData(WebhookKind.Teams, "https://hooks.slack.com/services/T0", false)]
    [InlineData(WebhookKind.Teams, "http://relay.corp.example/teams", true)] // listed in the installation's allowed targets
    [InlineData(WebhookKind.Teams, "http://10.1.2.3/teams", true)]
    [InlineData(WebhookKind.Teams, "http://10.1.2.4/teams", false)]
    public void Addresses_must_be_on_the_service_domains_or_allowed_internal_hosts(WebhookKind kind, string url, bool allowed)
    {
        var policy = new ScanTargetPolicy(["relay.corp.example", "10.1.2.3"]);
        Assert.Equal(allowed, ChatChannels.CheckAddress(kind, url, policy) is null);
    }

    [Fact]
    public void Only_the_scheme_and_host_of_an_address_are_shown()
    {
        Assert.Equal("https://hooks.slack.com/…", ChatChannels.Shown("https://hooks.slack.com/services/T0/B0/secret"));
        Assert.Equal("http://127.0.0.1:8080/…", ChatChannels.Shown("http://127.0.0.1:8080/x?token=secret"));
    }

    private static IEnumerable<string> Texts(JsonElement block)
    {
        if (block.TryGetProperty("text", out var text))
        {
            yield return text.GetProperty("text").GetString()!;
        }

        if (block.TryGetProperty("fields", out var fields))
        {
            foreach (var field in fields.EnumerateArray())
            {
                yield return field.GetProperty("text").GetString()!;
            }
        }
    }

    private static string ReportColon(string language) => language == "fr" ? "\u00a0: " : ": ";

    private static Project Project(string language) =>
        new() { Id = Guid.NewGuid(), Name = "Example <shop> @everyone", BaseUrl = "https://example.com/", DefaultLanguage = language };

    private static ScanFacts Facts(string language)
    {
        var project = Project(language);
        var scan = new Scan
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            Url = "https://example.com/",
            Status = ScanStatus.Completed,
            CreatedAt = new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero),
            ComparedScanId = Guid.NewGuid(),
            ComparedAt = DateTimeOffset.UtcNow,
        };
        var counts = new SeverityCounts(0, 0, 0, 0);
        return new ScanFacts(
            scan,
            project,
            12,
            new ScanScore(80, AccessibilityScore.Version, counts),
            scan.ComparedScanId,
            new ScanScore(90, AccessibilityScore.Version, counts),
            [
                new AlertIssue(1, "image-alt", "critical", "Images must have alternative text", ScanChangeKind.New, 3),
                new AlertIssue(2, "label", "critical", "Form elements must have labels", ScanChangeKind.Reopened, 1),
                new AlertIssue(3, "button-name", "serious", "Buttons must have discernible text", ScanChangeKind.New, 1),
            ],
            [new AlertIssue(4, "link-name", "minor", "Links must have discernible text", ScanChangeKind.Fixed, 2)]);
    }
}
