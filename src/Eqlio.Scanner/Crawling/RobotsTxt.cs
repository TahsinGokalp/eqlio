namespace Eqlio.Scanner.Crawling;

/// <summary>
/// The rules of a site's robots.txt for one crawler, following RFC 9309: the group naming the crawler's product
/// token applies, otherwise the <c>*</c> group; the longest matching rule decides and <c>allow</c> wins a tie.
/// <c>*</c> matches any characters and a trailing <c>$</c> anchors the end. Also lists the declared sitemaps.
/// </summary>
public sealed class RobotsTxt
{
    /// <summary>The most of a robots.txt file that is read, as RFC 9309 allows parsers to limit it.</summary>
    public const int MaxLength = 500 * 1024;

    private readonly List<Rule> _rules;

    private RobotsTxt(List<Rule> rules, List<string> sitemaps, TimeSpan? crawlDelay)
    {
        _rules = rules;
        Sitemaps = sitemaps;
        CrawlDelay = crawlDelay;
    }

    /// <summary>Everything is allowed: used when the site has no robots.txt or it could not be read.</summary>
    public static RobotsTxt AllowAll { get; } = new([], [], null);

    /// <summary>Nothing is allowed: used when the site answers with a server error (RFC 9309, section 2.3.1.4).</summary>
    public static RobotsTxt DisallowAll { get; } = new([new Rule("/", allow: false)], [], null);

    /// <summary>Sitemap addresses declared in the file, as written.</summary>
    public IReadOnlyList<string> Sitemaps { get; }

    /// <summary>The <c>crawl-delay</c> of the group that applies, if any.</summary>
    public TimeSpan? CrawlDelay { get; }

    public static RobotsTxt Parse(string content, string productToken)
    {
        var groups = new List<Group>();
        var sitemaps = new List<string>();
        Group? current = null;
        var lastWasAgent = false;

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine;
            var comment = line.IndexOf('#');
            if (comment >= 0)
            {
                line = line[..comment];
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();

            switch (key)
            {
                case "user-agent":
                    if (current is null || !lastWasAgent)
                    {
                        current = new Group();
                        groups.Add(current);
                    }

                    current.Agents.Add(value.ToLowerInvariant());
                    lastWasAgent = true;
                    continue;
                case "allow" or "disallow" when current is not null:
                    // An empty disallow allows everything; an empty allow says nothing.
                    if (value.Length > 0)
                    {
                        current.Rules.Add(new Rule(value, key == "allow"));
                    }

                    break;
                case "crawl-delay" when current is not null:
                    if (double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var seconds) && seconds >= 0)
                    {
                        current.CrawlDelay = TimeSpan.FromSeconds(Math.Min(seconds, 3600));
                    }

                    break;
                case "sitemap":
                    if (value.Length > 0)
                    {
                        sitemaps.Add(value);
                    }

                    break;
            }

            lastWasAgent = false;
        }

        var token = productToken.ToLowerInvariant();
        var matching = groups.Where(g => g.Agents.Contains(token)).ToList();
        if (matching.Count == 0)
        {
            matching = [.. groups.Where(g => g.Agents.Contains("*"))];
        }

        // Groups for the same crawler are merged (RFC 9309, section 2.2.1).
        var rules = matching.SelectMany(g => g.Rules).ToList();
        var delay = matching.Select(g => g.CrawlDelay).FirstOrDefault(d => d is not null);
        return new RobotsTxt(rules, sitemaps, delay);
    }

    /// <summary>Whether a path (with its query string) may be crawled.</summary>
    public bool IsAllowed(string pathAndQuery)
    {
        if (pathAndQuery == "/robots.txt")
        {
            return true;
        }

        var path = DecodeUnreserved(pathAndQuery);
        Rule? best = null;
        var bestLength = -1;
        foreach (var rule in _rules)
        {
            if (!rule.Matches(path))
            {
                continue;
            }

            var length = rule.Pattern.Length;
            if (length > bestLength || (length == bestLength && rule.Allow))
            {
                best = rule;
                bestLength = length;
            }
        }

        return best?.Allow ?? true;
    }

    /// <summary>Decodes only percent-escaped unreserved characters, so <c>/%7Euser</c> and <c>/~user</c> match alike.</summary>
    private static string DecodeUnreserved(string value)
    {
        if (!value.Contains('%'))
        {
            return value;
        }

        var builder = new System.Text.StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '%' && i + 2 < value.Length &&
                int.TryParse(value.AsSpan(i + 1, 2), System.Globalization.NumberStyles.HexNumber, null, out var code) &&
                (char.IsAsciiLetterOrDigit((char)code) || code is '-' or '.' or '_' or '~'))
            {
                builder.Append((char)code);
                i += 2;
            }
            else
            {
                builder.Append(value[i]);
            }
        }

        return builder.ToString();
    }

    private sealed class Group
    {
        public List<string> Agents { get; } = [];

        public List<Rule> Rules { get; } = [];

        public TimeSpan? CrawlDelay { get; set; }
    }

    private sealed class Rule
    {
        private readonly System.Text.RegularExpressions.Regex _regex;

        public Rule(string pattern, bool allow)
        {
            Pattern = pattern;
            Allow = allow;

            var decoded = DecodeUnreserved(pattern);
            var anchored = decoded.EndsWith('$');
            if (anchored)
            {
                decoded = decoded[..^1];
            }

            var expression = "^" + string.Join(".*", decoded.Split('*').Select(System.Text.RegularExpressions.Regex.Escape)) +
                             (anchored ? "$" : string.Empty);
            _regex = new System.Text.RegularExpressions.Regex(
                expression,
                System.Text.RegularExpressions.RegexOptions.CultureInvariant |
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.NonBacktracking);
        }

        public string Pattern { get; }

        public bool Allow { get; }

        public bool Matches(string path) => _regex.IsMatch(path);
    }
}
