using System.Text.RegularExpressions;
using Deque.AxeCore.Commons;
using Newtonsoft.Json.Linq;

namespace Eqlio.Scanner;

/// <summary>
/// Reads the text and background colours the rule engine measured for a contrast finding, so the palette tool can
/// take them in. The engine puts them in the data of its check as <c>fgColor</c> and <c>bgColor</c>.
/// </summary>
public static partial class ContrastColors
{
    public static (string? Foreground, string? Background) Read(AxeResultNode node)
    {
        foreach (var check in new[] { node.Any, node.All, node.None }.SelectMany(checks => checks ?? []))
        {
            if (check.Data is null)
            {
                continue;
            }

            JToken data;
            try
            {
                data = check.Data as JToken ?? JToken.FromObject(check.Data);
            }
            catch (ArgumentException)
            {
                continue;
            }

            if (data is not JObject values)
            {
                continue;
            }

            var foreground = Normalize(values.Value<string?>("fgColor"));
            var background = Normalize(values.Value<string?>("bgColor"));
            if (foreground is not null && background is not null)
            {
                return (foreground, background);
            }
        }

        return (null, null);
    }

    /// <summary>The lower-case <c>#rrggbb</c> form, or null for anything else.</summary>
    public static string? Normalize(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var text = value.Trim().ToLowerInvariant();
        if (ShortHex().IsMatch(text))
        {
            text = "#" + string.Concat(text[1..].Select(c => $"{c}{c}"));
        }

        return Hex().IsMatch(text) ? text : null;
    }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex Hex();

    [GeneratedRegex("^#[0-9a-f]{3}$")]
    private static partial Regex ShortHex();
}
