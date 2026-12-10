using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Ai.Review;

/// <summary>One numbered thing the model is asked to judge, with what a finding about it records.</summary>
/// <param name="Number">The item's number in the prompt, from 1.</param>
/// <param name="Selector">The element; null for a paragraph of text.</param>
/// <param name="Excerpt">What is judged, as read from the page.</param>
/// <param name="ImagePath">For an image, the file the worker took of it.</param>
public sealed record AiReviewItem(int Number, string? Selector, string Excerpt, string? ImagePath = null);

/// <summary>
/// Chooses what each kind of review asks the model about, and leaves out what the rule engine already finds: images
/// without an alternative or with one that looks like a file name, links and fields without a name, empty headings.
/// Those are issues or alternative-text suggestions already; the model is only asked to judge what is there.
/// </summary>
public static class AiReviewItems
{
    /// <summary>The most images sent in one request.</summary>
    public const int MaxImages = 6;

    /// <summary>The most links and buttons sent in one request.</summary>
    public const int MaxControls = 80;

    /// <summary>The most headings and labels sent in one request.</summary>
    public const int MaxHeadings = 60;

    /// <summary>The most characters of a page's text sent in one request.</summary>
    public const int MaxTextCharacters = 5000;

    /// <summary>Paragraphs shorter than this are not worth judging for plain language.</summary>
    public const int MinParagraphLength = 60;

    /// <summary>
    /// The images of a scanned page whose text alternative a model may judge: shown to assistive technology, with an
    /// alternative that the alternative-text suggestions would not offer to replace anyway.
    /// </summary>
    public static IEnumerable<InventoryImage> Images(PageInventory inventory) =>
        inventory.Images
            .Where(image => image.Kind != "area" && !image.Hidden && AltTextCandidates.Assess(image) is null)
            .DistinctBy(image => image.Selector)
            .Take(MaxImages);

    /// <summary>The languages plain language is judged in: those Eqlio's prompts are written and tested for.</summary>
    public static bool SupportsLanguage(string? language) =>
        language is not null && ExplanationPrompt.SupportedLanguages.Contains(language);

    /// <summary>
    /// Whether a page probably has something to judge for a kind, from the contents its scan read. Used for the number
    /// of requests shown before a run; a page without contents is counted, so the number is never too low.
    /// </summary>
    public static bool Planned(AiReviewKind kind, PageInventory? inventory) => inventory is null || kind switch
    {
        AiReviewKind.AltText => Images(inventory).Any(),
        AiReviewKind.Headings => inventory.Headings.Any(h => !string.IsNullOrWhiteSpace(h.Text))
            || inventory.Fields.Any(f => f.LabelSource != "none" && !string.IsNullOrWhiteSpace(f.Label)),
        AiReviewKind.PlainLanguage => SupportsLanguage(AltTextPrompt.PrimaryLanguage(inventory.Language)),
        // The contents do not list links; nearly every page has some.
        _ => true,
    };

    /// <summary>The numbered items of a kind on a page that was read.</summary>
    public static IReadOnlyList<AiReviewItem> For(AiReviewKind kind, AiReviewContent content) => kind switch
    {
        AiReviewKind.AltText => [.. content.Images
            .Where(i => i.ImagePath is not null && !string.IsNullOrWhiteSpace(i.Alt))
            .Take(MaxImages)
            .Select((i, n) => new AiReviewItem(n + 1, i.Selector, i.Alt.Trim(), i.ImagePath))],
        AiReviewKind.Links => [.. content.Controls
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .Take(MaxControls)
            .Select((c, n) => new AiReviewItem(n + 1, c.Selector, c.Name.Trim()))],
        AiReviewKind.Headings => [.. content.Headings
            .Where(h => !string.IsNullOrWhiteSpace(h.Text))
            .Select(h => (h.Selector, Text: h.Text.Trim()))
            .Concat(content.Fields
                .Where(f => !string.IsNullOrWhiteSpace(f.Label))
                .Select(f => (f.Selector, Text: f.Label.Trim())))
            .Take(MaxHeadings)
            .Select((h, n) => new AiReviewItem(n + 1, h.Selector, h.Text))],
        _ => Paragraphs(content),
    };

    private static List<AiReviewItem> Paragraphs(AiReviewContent content)
    {
        var items = new List<AiReviewItem>();
        var total = 0;
        foreach (var paragraph in content.Text)
        {
            var text = paragraph.Trim();
            if (text.Length < MinParagraphLength)
            {
                continue;
            }

            if (total + text.Length > MaxTextCharacters)
            {
                break;
            }

            total += text.Length;
            items.Add(new AiReviewItem(items.Count + 1, null, text));
        }

        return items;
    }

    /// <summary>
    /// Groups of links with the same text (ignoring case and spaces) that go to different addresses, by item number:
    /// worked out here and given to the model as a fact, so it only judges whether the context tells them apart.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<int>> SameTextDifferentTargets(AiReviewContent content, IReadOnlyList<AiReviewItem> items)
    {
        var controls = content.Controls.ToDictionary(c => c.Selector, StringComparer.Ordinal);
        return
        [
            .. items
                .Where(i => i.Selector is not null && controls.TryGetValue(i.Selector, out var c) && c.Kind == "link" && c.Target is not null)
                .GroupBy(i => string.Join(' ', i.Excerpt.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
                .Where(g => g.Select(i => Normalise(controls[i.Selector!].Target!)).Distinct().Count() > 1)
                .Select(g => (IReadOnlyList<int>)[.. g.Select(i => i.Number)]),
        ];
    }

    private static string Normalise(string target)
    {
        var hash = target.IndexOf('#');
        return (hash < 0 ? target : target[..hash]).TrimEnd('/');
    }
}
