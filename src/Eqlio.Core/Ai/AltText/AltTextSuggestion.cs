namespace Eqlio.Core.Ai.AltText;

/// <summary>Why an image is offered for a suggestion.</summary>
public enum AltTextReason
{
    /// <summary>The image has no text alternative at all.</summary>
    Missing,

    /// <summary>The text alternative looks like a file name (<c>IMG_1234.jpg</c>, <c>hero_banner-2x</c>).</summary>
    FileName,

    /// <summary>The text alternative says nothing about the image ("image", "photo", "resim", "Bild").</summary>
    Generic,

    /// <summary>The text alternative is longer than <see cref="AltTextCandidates.TooLongLength"/> characters.</summary>
    TooLong,
}

/// <summary>Where a suggestion is in its work.</summary>
public enum AltTextStatus
{
    /// <summary>Waiting for the worker to take the image from the page.</summary>
    Queued,

    /// <summary>The image and its surroundings were taken; waiting for the model.</summary>
    Suggesting,

    /// <summary>The model's suggestion is there, as a draft for a person to review.</summary>
    Ready,

    /// <summary>The image could not be taken, or the model gave no usable answer; <see cref="AltTextSuggestion.Error"/> says why.</summary>
    Failed,
}

/// <summary>What the image does on the page, as the model judged it; it decides what kind of text alternative fits.</summary>
public enum AltTextRole
{
    /// <summary>Conveys information: the alternative says what it shows that matters here.</summary>
    Informative,

    /// <summary>Inside a link or button: the alternative says where it goes or what it does.</summary>
    Functional,

    /// <summary>Adds nothing a reader would miss: an empty <c>alt=""</c> is suggested.</summary>
    Decorative,

    /// <summary>A chart, diagram or map: a short alternative, and a longer description elsewhere.</summary>
    Complex,

    /// <summary>An image of text: the alternative repeats the text.</summary>
    Text,
}

/// <summary>A person's decision on a suggestion. Nothing is written to the site, whatever it is.</summary>
public enum AltTextReview
{
    Draft,
    Approved,
    Rejected,
}

/// <summary>
/// A model's suggestion of a text alternative for one image of a scanned page. It is a draft until a person approves
/// it (with or without changes) or rejects it; approved ones can be copied or exported. Kept with the scan.
/// </summary>
public class AltTextSuggestion
{
    public const int SelectorMaxLength = 1000;
    public const int SourceMaxLength = 2000;
    public const int AltMaxLength = 1000;
    public const int LongDescriptionMaxLength = 4000;
    public const int NoteMaxLength = 1000;
    public const int ErrorMaxLength = 500;

    public Guid Id { get; set; }

    public Guid ScanId { get; set; }

    public long PageId { get; set; }

    /// <summary>The image's selector on the page, from the page's inventory.</summary>
    public required string Selector { get; set; }

    /// <summary><c>img</c>, <c>svg</c>, <c>input</c> or <c>role</c>, as in the inventory.</summary>
    public required string Kind { get; set; }

    public string? Source { get; set; }

    /// <summary>The text alternative the page has; null when it has none.</summary>
    public string? CurrentAlt { get; set; }

    public AltTextReason Reason { get; set; }

    public AltTextStatus Status { get; set; }

    /// <summary>Why the suggestion failed: <c>notFound</c>, <c>hidden</c>, <c>tooSmall</c>, <c>pageFailed</c>, <c>signInFailed</c>, <c>notConfigured</c>, <c>requestFailed</c>, <c>unreadable</c>.</summary>
    public string? Error { get; set; }

    /// <summary>The image as taken from the page and sent to the model, relative to the evidence store.</summary>
    public string? ImagePath { get; set; }

    /// <summary>What the worker read around the image; sent to the model as untrusted data.</summary>
    public AltTextContext? Context { get; set; }

    /// <summary>The language the alternative is written in: the page's language, else the one asked for.</summary>
    public string Language { get; set; } = "en";

    /// <summary>The language of the model's note: the interface language of the person who asked.</summary>
    public string NoteLanguage { get; set; } = "en";

    public AltTextRole? Role { get; set; }

    /// <summary>The suggested alternative; empty for a decorative image.</summary>
    public string? SuggestedAlt { get; set; }

    /// <summary>For a complex image, a draft of the longer description it needs.</summary>
    public string? LongDescription { get; set; }

    /// <summary>The model's short reason for the role and the wording.</summary>
    public string? Note { get; set; }

    public Guid? ProviderId { get; set; }

    public string? Model { get; set; }

    public AltTextReview Review { get; set; }

    /// <summary>The alternative a person approved: the suggestion as it was, or as they changed it.</summary>
    public string? ApprovedAlt { get; set; }

    public Guid? ReviewedById { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public Guid? RequestedById { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>What the worker read on the page around an image. Every text in it comes from the page and is untrusted.</summary>
public sealed record AltTextContext
{
    public const int TextLimit = 600;

    public string? PageTitle { get; init; }

    /// <summary>The <c>lang</c> of the page (or of the image's nearest element with one), as written.</summary>
    public string? Language { get; init; }

    public string? Alt { get; init; }

    public string? Title { get; init; }

    public string? AriaLabel { get; init; }

    public string? FileName { get; init; }

    /// <summary><c>link</c> or <c>button</c> when the image is inside one; null otherwise.</summary>
    public string? Control { get; init; }

    /// <summary>The address the link goes to.</summary>
    public string? LinkTarget { get; init; }

    /// <summary>The text of the link or button besides the image.</summary>
    public string? ControlText { get; init; }

    /// <summary>The caption of the figure the image is in.</summary>
    public string? Caption { get; init; }

    /// <summary>The nearest heading before the image.</summary>
    public string? Heading { get; init; }

    /// <summary>The text of the block around the image.</summary>
    public string? NearbyText { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }
}
