namespace Eqlio.Core.Scans;

/// <summary>
/// What a scanned page holds for the guided tests to list: its images and their text alternatives, its headings, its
/// form fields and their labels, its media, landmarks and skip links. Collected in the first viewport; every list is
/// cut at <see cref="ListLimit"/> items and its <c>…Truncated</c> flag set.
/// </summary>
public sealed record PageInventory
{
    public const int ListLimit = 300;
    public const int TextLimit = 300;
    public const int AddressLimit = 500;

    /// <summary>The <c>lang</c> attribute of the document element, as written; empty when there is none.</summary>
    public string? Language { get; init; }

    public string? Title { get; init; }

    public IReadOnlyList<InventoryImage> Images { get; init; } = [];

    public bool ImagesTruncated { get; init; }

    public IReadOnlyList<InventoryHeading> Headings { get; init; } = [];

    public bool HeadingsTruncated { get; init; }

    public IReadOnlyList<InventoryField> Fields { get; init; } = [];

    public bool FieldsTruncated { get; init; }

    public IReadOnlyList<InventoryMedia> Media { get; init; } = [];

    public bool MediaTruncated { get; init; }

    public IReadOnlyList<InventoryLandmark> Landmarks { get; init; } = [];

    /// <summary>Links to a place on the same page among the first focusable elements, such as "Skip to content".</summary>
    public IReadOnlyList<InventorySkipLink> SkipLinks { get; init; } = [];
}

/// <summary>An image: an <c>img</c>, <c>svg</c>, image button, image map area or an element with the role img.</summary>
/// <param name="Selector">A CSS selector of the element on the page; it identifies the item in the guided tests.</param>
/// <param name="Kind"><c>img</c>, <c>svg</c>, <c>input</c>, <c>area</c> or <c>role</c>.</param>
/// <param name="Alt">The <c>alt</c> attribute as written; null when there is none, empty for a decorative image.</param>
/// <param name="Name">The text a screen reader announces for it, from <c>alt</c>, ARIA or a title.</param>
/// <param name="Hidden">Hidden from assistive technology: <c>aria-hidden</c>, the role presentation or none, or an empty alt.</param>
/// <param name="LinkText">For an image inside a link or button, the text of the whole link or button.</param>
public sealed record InventoryImage(
    string Selector,
    string Kind,
    string? Source,
    string? Alt,
    string? Name,
    bool Hidden,
    bool InLink,
    string? LinkText);

/// <param name="Level">1 to 6, from the element or from <c>aria-level</c>.</param>
public sealed record InventoryHeading(string Selector, int Level, string Text);

/// <param name="Type">The element, with the input type: <c>input:text</c>, <c>select</c>, <c>textarea</c>.</param>
/// <param name="Label">The name a screen reader announces for the field; empty when it has none.</param>
/// <param name="LabelSource">Where the name comes from: <c>label</c>, <c>aria-labelledby</c>, <c>aria-label</c>, <c>title</c>, <c>placeholder</c> or <c>none</c>.</param>
/// <param name="Autocomplete">The <c>autocomplete</c> attribute as written.</param>
public sealed record InventoryField(
    string Selector,
    string Type,
    string? Label,
    string LabelSource,
    bool Required,
    string? Autocomplete);

/// <param name="Kind"><c>video</c>, <c>audio</c> or <c>embed</c> (a frame of a known video player).</param>
/// <param name="Captions">For video and audio: whether it has a <c>track</c> of the kind captions or subtitles.</param>
public sealed record InventoryMedia(
    string Selector,
    string Kind,
    string? Source,
    bool Captions,
    bool Autoplay,
    bool Muted,
    bool Controls);

/// <param name="Role">banner, navigation, main, complementary, contentinfo, search, form or region.</param>
public sealed record InventoryLandmark(string Role, string? Name);

public sealed record InventorySkipLink(string Text, string Target, bool TargetExists);

/// <summary>The inventory of one scanned page, kept apart from the page so lists of pages stay small.</summary>
public class ScanPageInventory
{
    public long PageId { get; set; }

    public required PageInventory Data { get; set; }
}
