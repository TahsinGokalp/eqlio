namespace Eqlio.Core.Projects;

/// <summary>
/// How the visitor toolbar appears on a project's site. Stored with the project as JSON; the
/// settings are written into the embed code as attributes, so the toolbar never asks for them.
/// </summary>
public class ToolbarSettings
{
    /// <summary><c>right</c> or <c>left</c>: the bottom corner the button sits in.</summary>
    public string Position { get; set; } = ToolbarRules.DefaultPosition;

    /// <summary>The button colour as <c>#rrggbb</c>; it must reach 4.5:1 against white.</summary>
    public string Color { get; set; } = ToolbarRules.DefaultColor;

    /// <summary>The toolbar's language when the page's own language is not one it speaks.</summary>
    public string Language { get; set; } = ToolbarRules.DefaultLanguage;

    /// <summary>The settings the toolbar offers, in <see cref="ToolbarRules.Features"/> order.</summary>
    public List<string> Features { get; set; } = [.. ToolbarRules.Features];
}

/// <summary>Allowed values for the visitor toolbar's settings; they match the toolbar script's own checks.</summary>
public static class ToolbarRules
{
    public const string DefaultPosition = "right";
    public const string DefaultColor = "#1d4ed8";
    public const string DefaultLanguage = "en";

    /// <summary>White text on the colour, and the colour as text on white (WCAG 1.4.3).</summary>
    public const double MinContrast = 4.5;

    public static readonly IReadOnlyList<string> Positions = ["right", "left"];
    public static readonly IReadOnlyList<string> Languages = Localization.InterfaceLanguages.All;
    public static readonly IReadOnlyList<string> Features = ["text", "spacing", "font", "colors", "links", "motion", "guide", "read"];

    /// <summary>Reads <c>#rgb</c> or <c>#rrggbb</c>; returns the lower-case long form, or null.</summary>
    public static string? NormalizeColor(string? value)
    {
        var text = value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (text.Length == 4 && text[0] == '#' && text.Skip(1).All(char.IsAsciiHexDigit))
        {
            text = $"#{text[1]}{text[1]}{text[2]}{text[2]}{text[3]}{text[3]}";
        }

        return text.Length == 7 && text[0] == '#' && text.Skip(1).All(char.IsAsciiHexDigit) ? text : null;
    }

    /// <summary>The WCAG contrast ratio of two <c>#rrggbb</c> colours.</summary>
    public static double Contrast(string first, string second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int index)
        {
            var c = Convert.ToInt32(hex.Substring(index, 2), 16) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }
}
