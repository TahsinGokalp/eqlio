using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Trackers;

/// <summary>A success criterion an issue fails.</summary>
public sealed record TicketCriterion(string Number, string Name, string Level);

/// <summary>
/// What an issue opened in a tracker says, before it is written in the tracker's format: its title, the rule, the
/// success criteria, the affected pages, the element and a link back to Eqlio. In English, like the rule engine's texts.
/// </summary>
/// <param name="Rule">The rule's short name, for example <c>Images must have alternative text</c>.</param>
/// <param name="RuleId">The rule's id; <c>manual</c> for an issue recorded in an audit.</param>
/// <param name="Pages">Up to <see cref="MaxPages"/> affected pages.</param>
/// <param name="PageCount">How many pages are affected in all.</param>
/// <param name="Link">The issue in Eqlio; empty when the installation has no public address.</param>
/// <param name="ScreenshotAttached">Whether the element's screenshot is attached to the issue.</param>
public sealed record TicketContent(
    string Title,
    string Rule,
    string RuleId,
    string? Description,
    string? HelpUrl,
    string? Impact,
    bool NeedsReview,
    IReadOnlyList<TicketCriterion> Criteria,
    IReadOnlyList<string> Pages,
    int PageCount,
    string? Selector,
    string? Html,
    string? Link,
    bool ScreenshotAttached = false)
{
    public const int MaxPages = 10;
    public const int TitleMaxLength = 250;
    public const int HtmlMaxLength = 2000;

    /// <summary>Shortens a title to what every tracker accepts.</summary>
    public static string ShortTitle(string title)
    {
        title = string.Join(' ', title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return title.Length <= TitleMaxLength ? title : title[..(TitleMaxLength - 1)] + "…";
    }

    private const string Intro = "Accessibility issue found by Eqlio.";

    private string CriteriaText => string.Join("; ", Criteria.Select(c => $"{c.Number} {c.Name} (Level {c.Level})"));

    private string? MorePages => PageCount > Pages.Count ? $"… and {PageCount - Pages.Count} more" : null;

    private string ScreenshotText => ScreenshotAttached ? "The element's screenshot is attached." : string.Empty;

    // Markdown (GitHub, GitLab) ------------------------------------------------------------------------------------

    /// <summary>The body in GitHub and GitLab flavoured Markdown.</summary>
    public string ToMarkdown()
    {
        var text = new StringBuilder();
        text.Append(Intro).Append("\n\n");
        text.Append("**Rule:** ").Append(Md(Rule));
        if (RuleId != Issues.Issue.ManualRuleId)
        {
            text.Append(" (").Append(Code(RuleId)).Append(')');
        }

        if (HelpUrl is not null)
        {
            text.Append(" – [rule documentation](").Append(MdUrl(HelpUrl)).Append(')');
        }

        text.Append('\n');
        if (Description is not null)
        {
            text.Append('\n').Append(Md(Description)).Append('\n');
        }

        text.Append('\n');
        if (Impact is not null)
        {
            text.Append("**Severity:** ").Append(Md(Impact)).Append(NeedsReview ? " (needs review)" : string.Empty).Append("  \n");
        }

        if (Criteria.Count > 0)
        {
            text.Append("**WCAG success criteria:** ").Append(Md(CriteriaText)).Append('\n');
        }

        if (Pages.Count > 0)
        {
            text.Append("\n**Affected pages (").Append(PageCount).Append("):**\n\n");
            foreach (var page in Pages)
            {
                text.Append("- <").Append(MdUrl(page)).Append(">\n");
            }

            if (MorePages is { } more)
            {
                text.Append("- ").Append(more).Append('\n');
            }
        }

        if (Selector is not null)
        {
            text.Append("\n**Element:** ").Append(Code(Selector)).Append('\n');
        }

        if (Html is not null)
        {
            var fence = Fence(Html);
            text.Append('\n').Append(fence).Append("html\n").Append(Html).Append('\n').Append(fence).Append('\n');
        }

        if (ScreenshotAttached)
        {
            text.Append('\n').Append(ScreenshotText).Append('\n');
        }

        if (Link is not null)
        {
            text.Append("\n[Open the issue in Eqlio](").Append(MdUrl(Link)).Append(")\n");
        }

        return text.ToString();
    }

    /// <summary>Escapes Markdown's special characters, and @ so that no one is mentioned.</summary>
    public static string Md(string text)
    {
        var escaped = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is '\\' or '`' or '*' or '_' or '[' or ']' or '<' or '>' or '#' or '|' or '~')
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
            if (c == '@')
            {
                // A zero-width joiner after @ keeps a name from becoming a mention.
                escaped.Append('⁠');
            }
        }

        return escaped.ToString().Replace("\r", string.Empty).Replace("\n", " ");
    }

    /// <summary>An inline code span that holds any text, with a fence longer than any run of backticks in it.</summary>
    public static string Code(string text)
    {
        text = text.Replace("\r", string.Empty).Replace("\n", " ");
        var longest = 0;
        var run = 0;
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        var pad = text.StartsWith('`') || text.EndsWith('`') ? " " : string.Empty;
        return fence + pad + text + pad + fence;
    }

    private static string Fence(string block)
    {
        var longest = 0;
        var run = 0;
        foreach (var c in block)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return new string('`', Math.Max(3, longest + 1));
    }

    /// <summary>An address that cannot end a Markdown link or autolink early.</summary>
    public static string MdUrl(string url) =>
        url.Replace(" ", "%20").Replace("<", "%3C").Replace(">", "%3E").Replace("(", "%28").Replace(")", "%29").Replace("\n", string.Empty);

    // Jira wiki markup (Data Center) ------------------------------------------------------------------------------

    /// <summary>The body in Jira's wiki markup, as Jira Data Center and Server take it.</summary>
    public string ToJiraWiki()
    {
        var text = new StringBuilder();
        text.Append(Intro).Append("\n\n");
        text.Append("*Rule:* ").Append(Wiki(Rule));
        if (RuleId != Issues.Issue.ManualRuleId)
        {
            text.Append(" ({{").Append(WikiCode(RuleId)).Append("}})");
        }

        if (HelpUrl is not null)
        {
            text.Append(" – [rule documentation|").Append(WikiUrl(HelpUrl)).Append(']');
        }

        text.Append('\n');
        if (Description is not null)
        {
            text.Append('\n').Append(Wiki(Description)).Append('\n');
        }

        text.Append('\n');
        if (Impact is not null)
        {
            text.Append("*Severity:* ").Append(Wiki(Impact)).Append(NeedsReview ? " (needs review)" : string.Empty).Append('\n');
        }

        if (Criteria.Count > 0)
        {
            text.Append("*WCAG success criteria:* ").Append(Wiki(CriteriaText)).Append('\n');
        }

        if (Pages.Count > 0)
        {
            text.Append("\n*Affected pages (").Append(PageCount).Append("):*\n");
            foreach (var page in Pages)
            {
                text.Append("* [").Append(WikiUrl(page)).Append("]\n");
            }

            if (MorePages is { } more)
            {
                text.Append("* ").Append(Wiki(more)).Append('\n');
            }
        }

        if (Selector is not null)
        {
            text.Append("\n*Element:* {{").Append(WikiCode(Selector)).Append("}}\n");
        }

        if (Html is not null)
        {
            text.Append("\n{noformat}\n").Append(Html.Replace("{noformat}", "{ noformat}")).Append("\n{noformat}\n");
        }

        if (ScreenshotAttached)
        {
            text.Append('\n').Append(ScreenshotText).Append('\n');
        }

        if (Link is not null)
        {
            text.Append("\n[Open the issue in Eqlio|").Append(WikiUrl(Link)).Append("]\n");
        }

        return text.ToString();
    }

    /// <summary>Escapes the characters Jira's wiki markup gives a meaning to.</summary>
    public static string Wiki(string text)
    {
        var escaped = new StringBuilder(text.Length);
        foreach (var c in text.Replace("\r", string.Empty).Replace("\n", " "))
        {
            if (c is '\\' or '*' or '_' or '{' or '}' or '[' or ']' or '|' or '!' or '^' or '~' or '+' or '-' or '#' or '?')
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.ToString();
    }

    /// <summary>Text inside a {{monospace}} span, which cannot hold braces.</summary>
    private static string WikiCode(string text) =>
        Wiki(text).Replace("\\{", "&#123;").Replace("\\}", "&#125;");

    private static string WikiUrl(string url) =>
        url.Replace(" ", "%20").Replace("|", "%7C").Replace("[", "%5B").Replace("]", "%5D").Replace("\n", string.Empty);

    // Atlassian Document Format (Jira Cloud) ---------------------------------------------------------------------

    /// <summary>The body as an Atlassian Document Format document, as Jira Cloud's REST API 3 takes it.</summary>
    public JsonObject ToAdf()
    {
        var content = new JsonArray { Paragraph(TextNode(Intro)) };
        var rule = new List<JsonNode> { TextNode("Rule: ", "strong"), TextNode(Rule) };
        if (RuleId != Issues.Issue.ManualRuleId)
        {
            rule.Add(TextNode(" ("));
            rule.Add(TextNode(RuleId, "code"));
            rule.Add(TextNode(")"));
        }

        if (HelpUrl is not null)
        {
            rule.Add(TextNode(" – "));
            rule.Add(LinkNode("rule documentation", HelpUrl));
        }

        content.Add(Paragraph([.. rule]));
        if (Description is not null)
        {
            content.Add(Paragraph(TextNode(Description)));
        }

        if (Impact is not null)
        {
            content.Add(Paragraph(TextNode("Severity: ", "strong"), TextNode(Impact + (NeedsReview ? " (needs review)" : string.Empty))));
        }

        if (Criteria.Count > 0)
        {
            content.Add(Paragraph(TextNode("WCAG success criteria: ", "strong"), TextNode(CriteriaText)));
        }

        if (Pages.Count > 0)
        {
            content.Add(Paragraph(TextNode($"Affected pages ({PageCount}):", "strong")));
            var items = new JsonArray();
            foreach (var page in Pages)
            {
                items.Add(new JsonObject { ["type"] = "listItem", ["content"] = new JsonArray { Paragraph(LinkNode(page, page)) } });
            }

            if (MorePages is { } more)
            {
                items.Add(new JsonObject { ["type"] = "listItem", ["content"] = new JsonArray { Paragraph(TextNode(more)) } });
            }

            content.Add(new JsonObject { ["type"] = "bulletList", ["content"] = items });
        }

        if (Selector is not null)
        {
            content.Add(Paragraph(TextNode("Element: ", "strong"), TextNode(Selector, "code")));
        }

        if (Html is not null)
        {
            content.Add(new JsonObject
            {
                ["type"] = "codeBlock",
                ["attrs"] = new JsonObject { ["language"] = "html" },
                ["content"] = new JsonArray { TextNode(Html) },
            });
        }

        if (ScreenshotAttached)
        {
            content.Add(Paragraph(TextNode(ScreenshotText)));
        }

        if (Link is not null)
        {
            content.Add(Paragraph(LinkNode("Open the issue in Eqlio", Link)));
        }

        return Doc(content);
    }

    /// <summary>Plain text as an Atlassian Document Format document: a paragraph per line, addresses as links.</summary>
    public static JsonObject PlainAdf(string text)
    {
        var content = new JsonArray();
        foreach (var line in text.Replace("\r", string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            content.Add(Uri.TryCreate(line, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
                ? Paragraph(LinkNode(line, line))
                : Paragraph(TextNode(line)));
        }

        return Doc(content);
    }

    private static JsonObject Doc(JsonArray content) =>
        new() { ["version"] = 1, ["type"] = "doc", ["content"] = content };

    private static JsonObject Paragraph(params JsonNode[] nodes) =>
        new() { ["type"] = "paragraph", ["content"] = new JsonArray(nodes) };

    private static JsonObject TextNode(string text, string? mark = null)
    {
        var node = new JsonObject { ["type"] = "text", ["text"] = text.Length == 0 ? " " : text };
        if (mark is not null)
        {
            node["marks"] = new JsonArray { new JsonObject { ["type"] = mark } };
        }

        return node;
    }

    private static JsonObject LinkNode(string text, string url) => new()
    {
        ["type"] = "text",
        ["text"] = text,
        ["marks"] = new JsonArray { new JsonObject { ["type"] = "link", ["attrs"] = new JsonObject { ["href"] = url } } },
    };

    // HTML (Azure DevOps) ---------------------------------------------------------------------------------------

    /// <summary>The body as HTML, as Azure DevOps keeps a work item's description.</summary>
    public string ToHtml()
    {
        var html = new StringBuilder();
        html.Append("<p>").Append(HtmlText(Intro)).Append("</p>");
        html.Append("<p><strong>Rule:</strong> ").Append(HtmlText(Rule));
        if (RuleId != Issues.Issue.ManualRuleId)
        {
            html.Append(" (<code>").Append(HtmlText(RuleId)).Append("</code>)");
        }

        if (HelpUrl is not null)
        {
            html.Append(" – <a href=\"").Append(HtmlText(HelpUrl)).Append("\">rule documentation</a>");
        }

        html.Append("</p>");
        if (Description is not null)
        {
            html.Append("<p>").Append(HtmlText(Description)).Append("</p>");
        }

        if (Impact is not null)
        {
            html.Append("<p><strong>Severity:</strong> ").Append(HtmlText(Impact)).Append(NeedsReview ? " (needs review)" : string.Empty).Append("</p>");
        }

        if (Criteria.Count > 0)
        {
            html.Append("<p><strong>WCAG success criteria:</strong> ").Append(HtmlText(CriteriaText)).Append("</p>");
        }

        if (Pages.Count > 0)
        {
            html.Append("<p><strong>Affected pages (").Append(PageCount).Append("):</strong></p><ul>");
            foreach (var page in Pages)
            {
                html.Append("<li><a href=\"").Append(HtmlText(page)).Append("\">").Append(HtmlText(page)).Append("</a></li>");
            }

            if (MorePages is { } more)
            {
                html.Append("<li>").Append(HtmlText(more)).Append("</li>");
            }

            html.Append("</ul>");
        }

        if (Selector is not null)
        {
            html.Append("<p><strong>Element:</strong> <code>").Append(HtmlText(Selector)).Append("</code></p>");
        }

        if (Html is not null)
        {
            html.Append("<pre><code>").Append(HtmlText(Html)).Append("</code></pre>");
        }

        if (ScreenshotAttached)
        {
            html.Append("<p>").Append(HtmlText(ScreenshotText)).Append("</p>");
        }

        if (Link is not null)
        {
            html.Append("<p><a href=\"").Append(HtmlText(Link)).Append("\">Open the issue in Eqlio</a></p>");
        }

        return html.ToString();
    }

    /// <summary>Plain text as HTML: a paragraph per line, addresses as links.</summary>
    public static string PlainHtml(string text) =>
        string.Concat(text.Replace("\r", string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line =>
            Uri.TryCreate(line, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
                ? $"<p><a href=\"{HtmlText(line)}\">{HtmlText(line)}</a></p>"
                : $"<p>{HtmlText(line)}</p>"));

    /// <summary>Escapes text for HTML; letters outside ASCII stay as they are.</summary>
    public static string HtmlText(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
