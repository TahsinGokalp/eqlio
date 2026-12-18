namespace Eqlio.Core.SignLanguage;

/// <summary>
/// A sign-language video recorded by an interpreter and uploaded to a project's library, with the written text it
/// renders. Bindings say where on the site it belongs; the visitor toolbar and the embeddable player offer it there
/// (see <c>docs/sign-language.md</c>).
/// </summary>
public class SignLanguageVideo
{
    public const int TitleMaxLength = 200;
    public const int InterpreterMaxLength = 200;
    public const int TranscriptMaxLength = 20_000;
    public const int MaxPerProject = 500;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public required string Title { get; set; }

    /// <summary>The sign language's code, one of <see cref="SignLanguages.Codes"/>.</summary>
    public required string Language { get; set; }

    /// <summary>Who signed it, when the interpreter wants to be named.</summary>
    public string? Interpreter { get; set; }

    /// <summary>The written text the video renders; it is shown with the video.</summary>
    public required string Transcript { get; set; }

    /// <summary>The uploaded file's name, without a path.</summary>
    public required string FileName { get; set; }

    /// <summary>The uploaded file's path relative to the storage directory.</summary>
    public required string FilePath { get; set; }

    /// <summary><c>video/mp4</c> or <c>video/webm</c>, told by the file's first bytes.</summary>
    public required string ContentType { get; set; }

    public long FileSize { get; set; }

    /// <summary>The length read from the file's header; null when the file does not say.</summary>
    public double? DurationSeconds { get; set; }

    /// <summary>Smaller copies made with ffmpeg, largest first; empty when none were made.</summary>
    public List<SignLanguageRendition> Renditions { get; set; } = [];

    public RenditionStatus RenditionStatus { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<SignLanguageBinding> Bindings { get; set; } = [];
}

/// <summary>A smaller copy of a video, at most <see cref="Height"/> pixels high.</summary>
public sealed record SignLanguageRendition(int Height, string FilePath, long FileSize);

public enum RenditionStatus
{
    /// <summary>No copies are made: ffmpeg is not configured.</summary>
    None,
    Pending,
    Done,
    Failed,
}

public enum BindingKind
{
    /// <summary>The whole page at <see cref="SignLanguageBinding.Url"/>.</summary>
    Page,

    /// <summary>A part of the page: the element a CSS selector finds, or the section under a heading with this text.</summary>
    Section,

    /// <summary>A document (a PDF, for example) the page links to; offered on every page that links to it.</summary>
    Document,

    /// <summary>A video on the page; the sign-language video plays alongside it, in step.</summary>
    Video,
}

/// <summary>Where a sign-language video belongs.</summary>
public class SignLanguageBinding
{
    public const int UrlMaxLength = 2048;
    public const int SectionMaxLength = 500;
    public const int MaxPerVideo = 100;

    public long Id { get; set; }

    public Guid VideoId { get; set; }

    public BindingKind Kind { get; set; }

    /// <summary>
    /// The page's address for a page or section, the document's address for a document and the video file's address for
    /// a video; normalised by <see cref="SignLanguageUrls.Normalize"/>.
    /// </summary>
    public required string Url { get; set; }

    /// <summary>For a section: a CSS selector of the element.</summary>
    public string? Selector { get; set; }

    /// <summary>For a section: the text of the heading the section starts with.</summary>
    public string? Heading { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
