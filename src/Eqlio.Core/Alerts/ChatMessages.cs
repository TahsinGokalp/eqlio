using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;

namespace Eqlio.Core.Alerts;

/// <summary>
/// The messages sent to chat channels (Slack, Microsoft Teams, Discord), in the project's language, each in the
/// service's own format: a title, the project, the counts of new and fixed issues, the new issues by severity, the
/// score, and a link to the scan (see <c>docs/chat-notifications.md</c>).
/// </summary>
public static class ChatMessages
{
    /// <summary>The most issues one message lists by name; the rest are counted.</summary>
    public const int MaxListedIssues = 5;

    private static readonly string[] Severities = ["critical", "serious", "moderate", "minor"];

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>What a message says, before it is put in a service's format.</summary>
    /// <param name="Facts">Name and value pairs, in order.</param>
    /// <param name="ListHeading">The heading of <paramref name="List"/>; empty when there is no list.</param>
    /// <param name="Link">The scan in the interface; empty without the installation's public address.</param>
    public sealed record Content(
        string Language,
        string Title,
        string? Text,
        IReadOnlyList<(string Name, string Value)> Facts,
        string? ListHeading,
        IReadOnlyList<string> List,
        string? More,
        (string Text, string Url)? Link);

    /// <summary>The message for one of a finished scan's events.</summary>
    public static string ForScan(WebhookKind kind, string eventType, ScanFacts facts, string? publicUrl) =>
        Format(kind, ContentForScan(eventType, facts, publicUrl));

    /// <summary>The message sent by "Send a test message".</summary>
    public static string ForPing(WebhookKind kind, Project project) => Format(kind, ContentForPing(project));

    public static Content ContentForPing(Project project)
    {
        var text = AlertText.For(project.DefaultLanguage);
        return new Content(text.Language, text["chat.title.test", project.Name], text["chat.test.body"], [(text["chat.project"], project.Name)], null, [], null, null);
    }

    public static Content ContentForScan(string eventType, ScanFacts facts, string? publicUrl)
    {
        var text = AlertText.For(facts.Project.DefaultLanguage);
        var report = text.Report;
        var project = facts.Project.Name;
        var compared = facts.Scan.ComparedAt is not null;
        var fixedCount = facts.FixedIssues.Count;

        var title = eventType switch
        {
            WebhookEvents.ScanFailed => text["chat.title.failed", project],
            WebhookEvents.IssuesNew => text["chat.title.new", project, report.Number(facts.NewIssues.Count)],
            WebhookEvents.IssuesFixed => text["chat.title.fixed", project, report.Number(fixedCount)],
            _ => text["chat.title.completed", project],
        };

        var pairs = new List<(string, string)> { (text["chat.project"], project) };
        string? body = null;
        if (facts.Failed)
        {
            body = text["intro.failed", facts.Scan.Url, report.Date(facts.Scan.CreatedAt)];
            pairs.Add((text["chat.problem"], report.Problem(facts.Scan.Problem, facts.Scan.Error)));
        }
        else
        {
            body = text["intro.completed", facts.Scan.Url, report.Date(facts.Scan.CreatedAt)];
            if (compared)
            {
                pairs.Add((text["chat.newCount"], report.Number(facts.NewIssues.Count)));
                pairs.Add((text["chat.fixedCount"], report.Number(fixedCount)));
                var bySeverity = Severities
                    .Select(severity => (Severity: severity, Count: facts.NewIssues.Count(issue => issue.Impact == severity)))
                    .Where(pair => pair.Count > 0)
                    .Select(pair => report[pair.Severity] + report.Colon + report.Number(pair.Count))
                    .ToList();
                pairs.Add((text["chat.severities"], bySeverity.Count > 0 ? string.Join(", ", bySeverity) : text["chat.none"]));
            }
            else
            {
                pairs.Add((text["chat.newCount"], text["chat.notCompared"]));
            }

            if (facts.Score is { Value: { } score })
            {
                var shown = facts.PreviousScore is { Value: { } before } && facts.PreviousScore.Version == facts.Score.Version
                    ? text["chat.scoreBefore", score, before]
                    : score.ToString(text.Culture);
                pairs.Add((text["chat.score"], shown));
            }

            pairs.Add((text["chat.pages"], report.Number(facts.CheckedPages)));
        }

        var listed = eventType switch
        {
            WebhookEvents.IssuesNew => facts.NewIssues,
            WebhookEvents.IssuesFixed => facts.FixedIssues,
            _ => [],
        };
        var list = listed.Take(MaxListedIssues)
            .Select(issue => text["chat.issueLine", RuleTexts.Help(text.Language, issue.RuleId, issue.Help).Text, report[issue.Impact], report.Number(issue.Pages)])
            .ToList();

        return new Content(
            text.Language,
            title,
            body,
            pairs,
            list.Count == 0 ? null : text[eventType == WebhookEvents.IssuesFixed ? "chat.listFixed" : "chat.listNew"],
            list,
            listed.Count > MaxListedIssues ? text["chat.more", report.Number(listed.Count - MaxListedIssues)] : null,
            publicUrl is null ? null : (text["chat.open"], publicUrl.TrimEnd('/') + $"/scans/{facts.Scan.Id}"));
    }

    public static string Format(WebhookKind kind, Content content) => kind switch
    {
        WebhookKind.Slack => Slack(content),
        WebhookKind.Teams => Teams(content),
        WebhookKind.Discord => Discord(content),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a chat channel."),
    };

    /// <summary>
    /// A Slack message with Block Kit blocks and a plain <c>text</c> for notifications. Text people entered is escaped
    /// (<c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c>), so a project name cannot mention a channel or add a link.
    /// </summary>
    private static string Slack(Content content)
    {
        var blocks = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "header",
                ["text"] = new JsonObject { ["type"] = "plain_text", ["text"] = Cut(content.Title, 150), ["emoji"] = false },
            },
        };
        if (content.Text is { } intro)
        {
            blocks.Add(Section(SlackEscape(intro)));
        }

        blocks.Add(new JsonObject
        {
            ["type"] = "section",
            ["fields"] = new JsonArray([.. content.Facts.Take(10).Select(pair => (JsonNode)new JsonObject
            {
                ["type"] = "mrkdwn",
                ["text"] = Cut($"*{SlackEscape(pair.Name)}*\n{SlackEscape(pair.Value)}", 2000),
            })]),
        });

        if (content.ListHeading is { } heading)
        {
            var list = new StringBuilder($"*{SlackEscape(heading)}*");
            foreach (var line in content.List)
            {
                list.Append("\n• ").Append(SlackEscape(line));
            }

            if (content.More is { } more)
            {
                list.Append('\n').Append(SlackEscape(more));
            }

            blocks.Add(Section(Cut(list.ToString(), 3000)));
        }

        if (content.Link is { } link)
        {
            blocks.Add(Section($"<{link.Url}|{SlackEscape(link.Text)}>"));
        }

        var message = new JsonObject
        {
            ["text"] = Cut(content.Title, 3000),
            ["blocks"] = blocks,
            ["unfurl_links"] = false,
        };
        return message.ToJsonString(Json);

        static JsonObject Section(string markdown) => new()
        {
            ["type"] = "section",
            ["text"] = new JsonObject { ["type"] = "mrkdwn", ["text"] = Cut(markdown, 3000) },
        };
    }

    private static string SlackEscape(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>
    /// A Teams message with one Adaptive Card (version 1.4, which Teams workflows show), in the project's language:
    /// a heading, a fact set, the list and a button that opens the scan.
    /// </summary>
    private static string Teams(Content content)
    {
        var body = new JsonArray
        {
            new JsonObject { ["type"] = "TextBlock", ["text"] = content.Title, ["size"] = "Large", ["weight"] = "Bolder", ["wrap"] = true, ["style"] = "heading" },
        };
        if (content.Text is { } intro)
        {
            body.Add(TextBlock(intro));
        }

        body.Add(new JsonObject
        {
            ["type"] = "FactSet",
            ["facts"] = new JsonArray([.. content.Facts.Select(pair => (JsonNode)new JsonObject { ["title"] = pair.Name, ["value"] = pair.Value })]),
        });

        if (content.ListHeading is { } heading)
        {
            body.Add(new JsonObject { ["type"] = "TextBlock", ["text"] = heading, ["weight"] = "Bolder", ["wrap"] = true });
            foreach (var line in content.List)
            {
                body.Add(TextBlock("- " + line));
            }

            if (content.More is { } more)
            {
                body.Add(TextBlock(more));
            }
        }

        var card = new JsonObject
        {
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["type"] = "AdaptiveCard",
            ["version"] = "1.4",
            ["lang"] = content.Language,
            ["speak"] = content.Title,
            ["body"] = body,
        };
        if (content.Link is { } link)
        {
            card["actions"] = new JsonArray { new JsonObject { ["type"] = "Action.OpenUrl", ["title"] = link.Text, ["url"] = link.Url } };
        }

        var message = new JsonObject
        {
            ["type"] = "message",
            ["summary"] = content.Title,
            ["attachments"] = new JsonArray
            {
                new JsonObject { ["contentType"] = "application/vnd.microsoft.card.adaptive", ["contentUrl"] = null, ["content"] = card },
            },
        };
        return message.ToJsonString(Json);

        static JsonObject TextBlock(string text) => new() { ["type"] = "TextBlock", ["text"] = text, ["wrap"] = true };
    }

    /// <summary>
    /// A Discord message with one embed. No mention is allowed (<c>allowed_mentions</c>), so a project name such as
    /// "@everyone" cannot ping a channel; Markdown characters in text people entered are escaped.
    /// </summary>
    private static string Discord(Content content)
    {
        var description = new StringBuilder();
        if (content.Text is { } intro)
        {
            description.Append(DiscordEscape(intro));
        }

        if (content.ListHeading is { } heading)
        {
            description.Append("\n\n**").Append(DiscordEscape(heading)).Append("**");
            foreach (var line in content.List)
            {
                description.Append("\n- ").Append(DiscordEscape(line));
            }

            if (content.More is { } more)
            {
                description.Append('\n').Append(DiscordEscape(more));
            }
        }

        if (content.Link is { } link)
        {
            description.Append("\n\n[").Append(DiscordEscape(link.Text)).Append("](").Append(link.Url).Append(')');
        }

        var embed = new JsonObject
        {
            ["title"] = Cut(content.Title, 256),
            ["description"] = Cut(description.ToString().Trim(), 4096),
            ["fields"] = new JsonArray([.. content.Facts.Take(25).Select(pair => (JsonNode)new JsonObject
            {
                ["name"] = Cut(pair.Name, 256),
                ["value"] = Cut(DiscordEscape(pair.Value), 1024),
                ["inline"] = pair.Value.Length <= 40,
            })]),
        };
        if (content.Link is { } scan)
        {
            embed["url"] = scan.Url;
        }

        var message = new JsonObject
        {
            ["username"] = "Eqlio",
            ["embeds"] = new JsonArray { embed },
            ["allowed_mentions"] = new JsonObject { ["parse"] = new JsonArray() },
        };
        return message.ToJsonString(Json);
    }

    private static string DiscordEscape(string value)
    {
        var escaped = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (c is '\\' or '*' or '_' or '~' or '`' or '|' or '[' or ']' or '(' or ')' or '<' or '>' or '#')
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.ToString();
    }

    private static string Cut(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
