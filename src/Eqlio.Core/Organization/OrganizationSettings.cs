namespace Eqlio.Core.Organization;

/// <summary>
/// Settings of the organisation that runs the installation (one per installation). A single row; the
/// appearance is stored as JSON, so report branding (name, logo) can be added next to it later.
/// </summary>
public class OrganizationSettings
{
    /// <summary>Always <see cref="SingletonId"/>.</summary>
    public int Id { get; set; } = SingletonId;

    public const int SingletonId = 1;

    public AppearanceSettings Appearance { get; set; } = new();

    /// <summary>The organisation's name as shown at the top of reports; none when empty.</summary>
    public string? ReportOrganisationName { get; set; }

    /// <summary>How long scan results are kept, for projects without a rule of their own.</summary>
    public Retention.RetentionSettings Retention { get; set; } = new();

    /// <summary>When the weekly digest e-mail is sent, for every user who gets it.</summary>
    public Alerts.DigestSchedule Digest { get; set; } = new();

    /// <summary>The scheduled time the last weekly digest was sent for; empty until one was.</summary>
    public DateTimeOffset? DigestSentFor { get; set; }

    /// <summary>How long the audit log keeps its entries and whether they keep IP addresses.</summary>
    public AuditLog.AuditLogSettings AuditLog { get; set; } = new();

    /// <summary>How long assistant conversations are kept and how many requests each person may make per day.</summary>
    public Ai.Assistant.AssistantSettings Assistant { get; set; } = new();

    /// <summary>Which kinds of AI review the installation offers.</summary>
    public Ai.Review.AiReviewSettings AiReview { get; set; } = new();

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>The panel's theme colour, for every user of the installation.</summary>
public class AppearanceSettings
{
    /// <summary>One of <see cref="AppearanceRules.Palettes"/>, or <c>custom</c>.</summary>
    public string Palette { get; set; } = AppearanceRules.DefaultPalette;

    /// <summary>The organisation's own colour as <c>#rrggbb</c>; set only when <see cref="Palette"/> is <c>custom</c>.</summary>
    public string? CustomColor { get; set; }
}

/// <summary>
/// Allowed theme colours. The interface derives the dark theme and the hover and pressed tones from the colour;
/// the colour itself must work as text on the light theme's surfaces, which the interface checks the same way.
/// </summary>
public static class AppearanceRules
{
    public const string DefaultPalette = "indigo";
    public const string Custom = "custom";

    /// <summary>The ready palettes, each checked in both themes by the interface's tests.</summary>
    public static readonly IReadOnlyList<string> Palettes = ["indigo", "blue", "teal", "green", "violet", "magenta", "orange", "graphite"];

    /// <summary>The light-theme colour of each ready palette, the same as <c>paletteColors</c> in the interface (checked in the tests).</summary>
    public static readonly IReadOnlyDictionary<string, string> PaletteColors = new Dictionary<string, string>
    {
        ["indigo"] = "#3b3fd8",
        ["blue"] = "#1d4ed8",
        ["teal"] = "#0f766e",
        ["green"] = "#166534",
        ["violet"] = "#6d28d9",
        ["magenta"] = "#be185d",
        ["orange"] = "#c2410c",
        ["graphite"] = "#262626",
    };

    /// <summary>
    /// The colour of a setting for reports, which are printed on white: the palette's colour or the custom one when it
    /// has 4.5:1 against white, and otherwise the default palette's.
    /// </summary>
    public static string ReportColor(AppearanceSettings? settings)
    {
        var fallback = PaletteColors[DefaultPalette];
        var color = settings?.Palette == Custom
            ? NormalizeColor(settings.CustomColor)
            : settings?.Palette is { } palette && PaletteColors.TryGetValue(palette, out var value) ? value : fallback;
        return color is not null && ContrastWithWhite(color) >= MinContrast ? color : fallback;
    }

    /// <summary>The contrast of a <c>#rrggbb</c> colour with white.</summary>
    public static double ContrastWithWhite(string color) => 1.05 / (Luminance(color) + 0.05);

    /// <summary>Text in the theme colour and text on it (WCAG 1.4.3).</summary>
    public const double MinContrast = 4.5;

    /// <summary>
    /// Lightness of the light theme's neutral surfaces, as <c>oklch(L 0 0)</c> in the interface's style sheet: page,
    /// side menu, muted and accent backgrounds, and the text on the theme colour. Such a grey has the relative
    /// luminance L³.
    /// </summary>
    private static readonly double[] LightSurfaces = [1, 0.985, 0.96];

    /// <summary>The lowest contrast of a <c>#rrggbb</c> colour against the light theme's surfaces.</summary>
    public static double LowestContrast(string color)
    {
        var luminance = Luminance(color);
        return LightSurfaces
            .Select(l => Math.Pow(l, 3))
            .Min(surface => (Math.Max(luminance, surface) + 0.05) / (Math.Min(luminance, surface) + 0.05));
    }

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
