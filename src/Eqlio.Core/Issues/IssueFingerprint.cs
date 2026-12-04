using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Issues;

/// <summary>
/// Tells whether two findings are the same issue: the same rule failing on the same element, on one page or across
/// pages and scans. The element is described by its position in the document and its markup, with the parts that
/// change from page to page or from load to load taken out. The finding type is not part of it: an element the engine
/// could not decide on and later found failing is the same issue. See <c>docs/issue-grouping.md</c>.
/// </summary>
public static partial class IssueFingerprint
{
    /// <summary>Attributes that identify an element and do not hold text meant for people.</summary>
    private static readonly HashSet<string> KeptAttributes = new(StringComparer.Ordinal)
    {
        "role", "type", "name", "for", "href", "src", "action", "method", "rel",
    };

    /// <summary>Attributes whose value is an address.</summary>
    private static readonly HashSet<string> AddressAttributes = new(StringComparer.Ordinal) { "href", "src", "action" };

    /// <summary>The fingerprint (64 hexadecimal characters) and the text it was computed from.</summary>
    /// <param name="path">
    /// The element's path from the document root (the engine's ancestry selector); falls back to its selector
    /// when the engine gave no path.
    /// </param>
    /// <param name="html">The element's markup as the engine reported it (possibly cut short).</param>
    public static (string Fingerprint, string Signature) Compute(string ruleId, string? path, string? html)
    {
        var signature = Signature(ruleId, path, html);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(signature));
        return (Convert.ToHexStringLower(hash), signature);
    }

    /// <summary>The normalised text the fingerprint is the hash of.</summary>
    public static string Signature(string ruleId, string? path, string? html) =>
        $"{ruleId}\n{NormalizeSelector(path)}\n{HtmlSkeleton(html)}";

    /// <summary>
    /// Takes out position numbers (<c>:nth-child(3)</c>, <c>:first-child</c> …) and replaces the generated parts of
    /// ids, classes and attribute values with <c>*</c>. A selector inside frames or shadow roots (a JSON list)
    /// becomes its parts joined with <c> | </c>.
    /// </summary>
    public static string NormalizeSelector(string? selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
        {
            return string.Empty;
        }

        var parts = SelectorParts(selector.Trim());
        return string.Join(" | ", parts.Select(NormalizeOne));

        static string NormalizeOne(string part)
        {
            var text = PositionalPseudo().Replace(part, string.Empty);
            text = IdOrClass().Replace(text, match => match.Groups["sigil"].Value + NormalizeName(match.Groups["name"].Value));
            text = AttributeValue().Replace(text, match =>
                $"[{match.Groups["attr"].Value}{match.Groups["op"].Value}\"{NormalizeName(match.Groups["value"].Value)}\"]");
            text = Combinator().Replace(text, match => match.Value.Trim() is { Length: > 0 } c ? $" {c} " : " ");
            return text.Trim();
        }
    }

    /// <summary>
    /// The element's tags in order, without text, comments and closing tags; of the attributes only those that
    /// identify the element are kept (<c>role</c>, <c>type</c>, <c>name</c>, <c>for</c>, <c>href</c>, <c>src</c>,
    /// <c>action</c>, <c>method</c>, <c>rel</c>), sorted, with addresses cut to their path and generated parts
    /// replaced with <c>*</c>. Ids, classes, state (<c>aria-*</c>, <c>class</c>), inline styles, <c>data-*</c> and
    /// text attributes (<c>alt</c>, <c>title</c>, <c>aria-label</c>, <c>value</c>) are left out.
    /// </summary>
    public static string HtmlSkeleton(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (Match tag in OpeningTag().Matches(Comment().Replace(html, string.Empty)))
        {
            var attributes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (Match attribute in Attribute().Matches(tag.Groups["attrs"].Value))
            {
                var name = attribute.Groups["name"].Value.ToLowerInvariant();
                if (!KeptAttributes.Contains(name) || attributes.ContainsKey(name))
                {
                    continue;
                }

                var value = attribute.Groups["dq"].Success ? attribute.Groups["dq"].Value
                    : attribute.Groups["sq"].Success ? attribute.Groups["sq"].Value
                    : attribute.Groups["bare"].Value;
                attributes[name] = AddressAttributes.Contains(name) ? NormalizeAddress(value) : NormalizeName(value.Trim().ToLowerInvariant());
            }

            builder.Append('<').Append(tag.Groups["tag"].Value.ToLowerInvariant());
            foreach (var (name, value) in attributes)
            {
                builder.Append(' ').Append(name).Append("=\"").Append(value).Append('"');
            }

            builder.Append('>');
        }

        return builder.ToString();
    }

    /// <summary>
    /// Replaces the generated parts of a name: split at <c>-</c>, <c>_</c>, <c>:</c> and <c>.</c>, each part that
    /// contains a digit or a CSS escape becomes <c>*</c> (<c>menu-item-123</c> → <c>menu-item-*</c>,
    /// <c>ember482</c> → <c>*</c>, <c>\:r1\:</c> → <c>*</c>).
    /// </summary>
    public static string NormalizeName(string name)
    {
        if (name.Length == 0)
        {
            return name;
        }

        // CSS escapes (\31 23, \:) are generated more often than written; treat the whole name as one part.
        if (name.Contains('\\'))
        {
            return "*";
        }

        var builder = new StringBuilder(name.Length);
        var start = 0;
        for (var i = 0; i <= name.Length; i++)
        {
            if (i < name.Length && name[i] is not ('-' or '_' or ':' or '.'))
            {
                continue;
            }

            var part = name.AsSpan(start, i - start);
            builder.Append(part.ContainsAnyInRange('0', '9') ? "*" : part);
            if (i < name.Length)
            {
                builder.Append(name[i]);
            }

            start = i + 1;
        }

        return builder.ToString();
    }

    /// <summary>
    /// Keeps an address's path without query and fragment; path segments that look generated (long hexadecimal
    /// or mixed letter-and-digit hashes, UUIDs) become <c>*</c>. Plain numbers stay, since <c>/item/1</c> and
    /// <c>/item/2</c> are different links.
    /// </summary>
    public static string NormalizeAddress(string address)
    {
        var value = address.Trim();
        var end = value.IndexOfAny(['?', '#']);
        if (end >= 0)
        {
            value = value[..end];
        }

        return HashLike().Replace(value, "*");
    }

    private static List<string> SelectorParts(string selector)
    {
        if (selector.StartsWith('['))
        {
            try
            {
                var parts = new List<string>();
                Collect(JsonDocument.Parse(selector).RootElement, parts);
                return parts;
            }
            catch (JsonException)
            {
                // An attribute selector such as [role="banner"], not a list.
            }
        }

        return [selector];

        static void Collect(JsonElement element, List<string> parts)
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, parts);
                }
            }
            else if (element.ValueKind == JsonValueKind.String)
            {
                parts.Add(element.GetString()!);
            }
        }
    }

    [GeneratedRegex(@":(?:nth-child|nth-last-child|nth-of-type|nth-last-of-type)\([^)]*\)|:(?:first|last|only)-(?:child|of-type)\b", RegexOptions.IgnoreCase)]
    private static partial Regex PositionalPseudo();

    [GeneratedRegex(@"(?<sigil>[#.])(?<name>(?:\\[0-9a-fA-F]{1,6}\s?|\\.|[\w\- -￿])+)")]
    private static partial Regex IdOrClass();

    [GeneratedRegex(@"\[(?<attr>[\w\-:]+)(?<op>[~|^$*]?=)\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\]\s]+))\s*\]")]
    private static partial Regex AttributeValue();

    [GeneratedRegex(@"\s*(?:>|\+|~(?!=))\s*|\s+")]
    private static partial Regex Combinator();

    [GeneratedRegex(@"<!--.*?(?:-->|$)", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"<(?<tag>[a-zA-Z][\w:-]*)(?<attrs>[^>]*)>?")]
    private static partial Regex OpeningTag();

    [GeneratedRegex(@"(?<name>[^\s""'>/=]+)(?:\s*=\s*(?:""(?<dq>[^""]*)""?|'(?<sq>[^']*)'?|(?<bare>[^\s>]+)))?")]
    private static partial Regex Attribute();

    [GeneratedRegex(@"(?<=^|/)(?:[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}|(?=[^/]*[0-9])(?=[^/]*[a-zA-Z])[0-9a-zA-Z]{16,})(?=$|/)|(?<=[.\-_])(?=[0-9a-f]*[0-9])(?=[0-9a-f]*[a-f])[0-9a-f]{6,}(?=\.)")]
    private static partial Regex HashLike();
}
