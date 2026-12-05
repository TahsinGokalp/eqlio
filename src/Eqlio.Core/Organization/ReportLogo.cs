using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Eqlio.Core.Organization;

/// <summary>
/// A logo shown at the top of reports: the installation's (no project) or one project's own, which replaces it for that
/// project's reports. The file is stored as checked: a PNG as uploaded, an SVG after <see cref="SvgSanitizer"/>.
/// </summary>
public class ReportLogo
{
    public Guid Id { get; set; }

    /// <summary>The project the logo is for; null for the installation's logo.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary><c>image/png</c> or <c>image/svg+xml</c>.</summary>
    public string ContentType { get; set; } = string.Empty;

    public byte[] Data { get; set; } = [];

    /// <summary>The logo's text alternative, read out in place of the image in the HTML and the PDF.</summary>
    public string AltText { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>The file as a <c>data:</c> address, so a report stays one self-contained file.</summary>
    public string DataUri() => $"data:{ContentType};base64,{Convert.ToBase64String(Data)}";
}

/// <summary>What a report logo may be.</summary>
public static class ReportLogoRules
{
    public const string Png = "image/png";
    public const string Svg = "image/svg+xml";

    /// <summary>The largest file accepted, before an SVG is cleaned.</summary>
    public const int MaxBytes = 256 * 1024;

    public const int MaxAltTextLength = 200;

    public const int MaxOrganisationNameLength = 200;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// Reads an uploaded logo given as a <c>data:image/png;base64,…</c> or <c>data:image/svg+xml;base64,…</c> address.
    /// A PNG must start with the PNG signature; an SVG is cleaned of everything that could run or load something.
    /// Returns an English error, or null when <paramref name="contentType"/> and <paramref name="data"/> are set.
    /// </summary>
    public static string? TryRead(string? dataUri, out string contentType, out byte[] data)
    {
        contentType = string.Empty;
        data = [];
        var text = dataUri?.Trim() ?? string.Empty;
        var comma = text.IndexOf(',');
        if (!text.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || comma < 0)
        {
            return "Upload the logo as a PNG or SVG file.";
        }

        var header = text[5..comma].ToLowerInvariant();
        var type = header.Split(';')[0];
        if (!header.EndsWith(";base64", StringComparison.Ordinal) || (type != Png && type != Svg))
        {
            return "Upload the logo as a PNG or SVG file.";
        }

        // Base64 is a third longer than the file; anything clearly over the limit is refused before decoding.
        if (text.Length - comma - 1 > ((MaxBytes + 2) / 3 * 4) + 4)
        {
            return $"The logo may be at most {MaxBytes / 1024} KiB.";
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(text[(comma + 1)..]);
        }
        catch (FormatException)
        {
            return "The logo could not be read.";
        }

        if (bytes.Length == 0)
        {
            return "The logo file is empty.";
        }

        if (bytes.Length > MaxBytes)
        {
            return $"The logo may be at most {MaxBytes / 1024} KiB.";
        }

        if (type == Png)
        {
            if (!bytes.AsSpan().StartsWith(PngSignature))
            {
                return "The file is not a PNG image.";
            }

            contentType = Png;
            data = bytes;
            return null;
        }

        var cleaned = SvgSanitizer.Sanitize(bytes);
        if (cleaned is null)
        {
            return "The file is not an SVG image that can be used.";
        }

        contentType = Svg;
        data = cleaned;
        return null;
    }
}

/// <summary>
/// Cleans an SVG logo so that it can only draw: every element and attribute not on a list of drawing ones is removed,
/// with scripts, event handlers, embedded HTML, animations and every reference to anything outside the file. A
/// document type declaration (entities) is refused. Returns the cleaned file, or null when it is not an SVG document.
/// </summary>
public static class SvgSanitizer
{
    private static readonly XNamespace SvgNs = "http://www.w3.org/2000/svg";
    private static readonly XNamespace XlinkNs = "http://www.w3.org/1999/xlink";

    /// <summary>Elements kept. Any other element is removed with everything in it.</summary>
    private static readonly HashSet<string> Elements =
    [
        "svg", "g", "defs", "symbol", "use", "title", "desc", "path", "rect", "circle", "ellipse", "line", "polyline",
        "polygon", "text", "tspan", "textPath", "linearGradient", "radialGradient", "stop", "clipPath", "mask", "pattern",
        "marker", "filter", "feBlend", "feColorMatrix", "feComponentTransfer", "feComposite", "feFlood", "feGaussianBlur",
        "feMerge", "feMergeNode", "feOffset", "feFuncA", "feFuncR", "feFuncG", "feFuncB",
    ];

    /// <summary>Elements that are removed but whose content is kept, such as a link around the drawing.</summary>
    private static readonly HashSet<string> Unwrapped = ["a", "switch"];

    /// <summary>Attributes kept, besides <c>href</c> to a part of the same file. Anything else is removed.</summary>
    private static readonly HashSet<string> Attributes =
    [
        "id", "class", "width", "height", "x", "y", "x1", "x2", "y1", "y2", "cx", "cy", "r", "rx", "ry", "fx", "fy", "d",
        "points", "viewBox", "preserveAspectRatio", "transform", "fill", "fill-opacity", "fill-rule", "stroke",
        "stroke-width", "stroke-linecap", "stroke-linejoin", "stroke-miterlimit", "stroke-dasharray", "stroke-dashoffset",
        "stroke-opacity", "opacity", "color", "clip-path", "clip-rule", "mask", "filter", "font-family", "font-size",
        "font-weight", "font-style", "text-anchor", "dominant-baseline", "letter-spacing", "word-spacing",
        "text-decoration", "offset", "stop-color", "stop-opacity", "gradientUnits", "gradientTransform", "spreadMethod",
        "patternUnits", "patternContentUnits", "patternTransform", "clipPathUnits", "maskUnits", "maskContentUnits",
        "markerWidth", "markerHeight", "markerUnits", "refX", "refY", "orient", "marker-start", "marker-mid", "marker-end",
        "dx", "dy", "rotate", "textLength", "lengthAdjust", "visibility", "display", "style", "version", "role",
        "aria-label", "aria-hidden", "stdDeviation", "in", "in2", "result", "mode", "operator", "k1", "k2", "k3", "k4",
        "values", "type", "tableValues", "slope", "intercept", "amplitude", "exponent", "flood-color", "flood-opacity",
        "filterUnits", "primitiveUnits", "vector-effect", "shape-rendering", "paint-order", "mix-blend-mode", "isolation",
    ];

    public static byte[]? Sanitize(byte[] file)
    {
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreProcessingInstructions = true,
                IgnoreComments = true,
                MaxCharactersInDocument = ReportLogoRules.MaxBytes * 2L,
            };
            using var stream = new MemoryStream(file);
            using var reader = XmlReader.Create(stream, settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return null;
        }

        var root = document.Root;
        if (root is null || root.Name != SvgNs + "svg")
        {
            return null;
        }

        Clean(root);
        document.Declaration = null;
        var cleaned = root.ToString(SaveOptions.DisableFormatting);
        return Encoding.UTF8.GetBytes(cleaned);
    }

    private static void Clean(XElement element)
    {
        foreach (var attribute in element.Attributes().ToList())
        {
            if (!KeepAttribute(attribute))
            {
                attribute.Remove();
            }
        }

        foreach (var child in element.Elements().ToList())
        {
            var name = child.Name.Namespace == SvgNs ? child.Name.LocalName : null;
            if (name is not null && Elements.Contains(name))
            {
                Clean(child);
            }
            else if (name is not null && Unwrapped.Contains(name))
            {
                Clean(child);
                child.ReplaceWith(child.Nodes());
            }
            else
            {
                child.Remove();
            }
        }

        // Character data inside a kept element is text to draw (text, title); nothing in it is read as markup.
        foreach (var data in element.Nodes().OfType<XCData>().ToList())
        {
            data.ReplaceWith(new XText(data.Value));
        }
    }

    private static bool KeepAttribute(XAttribute attribute)
    {
        if (attribute.IsNamespaceDeclaration)
        {
            // Only the SVG and XLink namespaces are kept; elements and attributes of any other were removed.
            return attribute.Value == SvgNs.NamespaceName || attribute.Value == XlinkNs.NamespaceName;
        }

        var name = attribute.Name;
        if (name.LocalName == "href" && (name.Namespace == XNamespace.None || name.Namespace == XlinkNs))
        {
            return attribute.Value.TrimStart().StartsWith('#');
        }

        if (name.Namespace == XNamespace.Xml)
        {
            return name.LocalName is "space" or "lang";
        }

        if (name.Namespace != XNamespace.None || !Attributes.Contains(name.LocalName))
        {
            return false;
        }

        return SafeValue(attribute.Value);
    }

    /// <summary>
    /// A value may refer only to a part of the same file (<c>url(#id)</c>); <c>@import</c>, escapes that could hide
    /// one, and script addresses are refused.
    /// </summary>
    private static bool SafeValue(string value)
    {
        var lower = value.ToLowerInvariant();
        if (lower.Contains('\\') || lower.Contains("@import") || lower.Contains("javascript:") || lower.Contains("expression("))
        {
            return false;
        }

        var index = 0;
        while ((index = lower.IndexOf("url(", index, StringComparison.Ordinal)) >= 0)
        {
            var rest = lower[(index + 4)..].TrimStart(' ', '\t', '"', '\'');
            if (!rest.StartsWith('#'))
            {
                return false;
            }

            index += 4;
        }

        return true;
    }
}
