namespace Eqlio.Core.Ai.Review;

/// <summary>
/// What an AI review judges: things rules can find but not judge, such as whether a text alternative fits its image.
/// Each kind is switched on and off on its own and asked for on its own.
/// </summary>
public enum AiReviewKind
{
    /// <summary>Whether an image's existing text alternative says what it shows and does here; needs a model that sees images.</summary>
    AltText,

    /// <summary>Whether link and button texts make sense out of context, and the same text leads to different places.</summary>
    Links,

    /// <summary>Whether headings describe their content and form labels say what a field is for.</summary>
    Headings,

    /// <summary>Readability: long sentences, unexplained abbreviations and jargon, in the page's language.</summary>
    PlainLanguage,
}

/// <summary>Where a review run is in its work.</summary>
public enum AiReviewRunStatus
{
    /// <summary>Waiting for the worker to read the pages.</summary>
    Reading,

    /// <summary>The pages were read; the model is being asked.</summary>
    Reviewing,

    /// <summary>Every page is done or failed.</summary>
    Completed,
}

/// <summary>Where one page of a run is in its work.</summary>
public enum AiReviewPageStatus
{
    Queued,

    /// <summary>The worker read the page; waiting for the model.</summary>
    Read,

    Done,

    /// <summary>The page could not be read, or every request about it failed; <see cref="AiReviewPage.Error"/> says why.</summary>
    Failed,
}

/// <summary>How sure the model says it is about a finding.</summary>
public enum AiReviewConfidence
{
    Low,
    Medium,
    High,
}

/// <summary>A person's decision on a finding. Only an accepted finding becomes an issue.</summary>
public enum AiReviewFindingStatus
{
    /// <summary>Not looked at yet.</summary>
    Open,

    /// <summary>A person decided it is not a problem.</summary>
    Dismissed,

    /// <summary>A person decided it is a problem; it was recorded as a manual issue.</summary>
    Accepted,
}

/// <summary>
/// One review of some of a scan's pages, asked for by a person. Its findings are suggestions: they are not issues, do
/// not count in the score and are shown apart until a person accepts one.
/// </summary>
public class AiReviewRun
{
    public Guid Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The kinds asked for, in the order of <see cref="AiReviewKind"/>.</summary>
    public List<AiReviewKind> Kinds { get; set; } = [];

    /// <summary>The interface language of the person who asked: the findings are explained in it.</summary>
    public string Language { get; set; } = "en";

    /// <summary>The audit whose sample the pages were limited to; empty for all the scan's pages.</summary>
    public Guid? AuditId { get; set; }

    public AiReviewRunStatus Status { get; set; }

    /// <summary>The most requests the run may send, as shown before it started: one per page and kind with something to judge.</summary>
    public int RequestsPlanned { get; set; }

    /// <summary>The requests sent so far, failed ones included.</summary>
    public int RequestsSent { get; set; }

    /// <summary>The person agreed that pages behind the project's sign-in are sent to the provider.</summary>
    public bool SignedInConfirmed { get; set; }

    public Guid? RequestedById { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<AiReviewPage> Pages { get; set; } = [];
}

/// <summary>One page of a run, with what the worker read on it.</summary>
public class AiReviewPage
{
    public const int ErrorMaxLength = 200;

    public long Id { get; set; }

    public Guid RunId { get; set; }

    public long PageId { get; set; }

    /// <summary>
    /// The kinds the model may be asked about for this page, as counted before the run started; a kind left out here is
    /// never sent, so a run sends no more requests than it showed.
    /// </summary>
    public List<AiReviewKind> Kinds { get; set; } = [];

    public AiReviewPageStatus Status { get; set; }

    /// <summary><c>pageFailed</c>, <c>signInFailed</c>, <c>notConfigured</c>, <c>requestFailed</c> or <c>unreadable</c>.</summary>
    public string? Error { get; set; }

    /// <summary>What the worker read; every text in it comes from the page and is untrusted.</summary>
    public AiReviewContent? Content { get; set; }

    /// <summary>
    /// How each kind went on this page, by its camel-case name: <c>done</c>, <c>nothing</c> (nothing to judge, no
    /// request), <c>unsupportedLanguage</c> (no request), <c>notConfigured</c>, <c>requestFailed</c> or <c>unreadable</c>.
    /// </summary>
    public Dictionary<string, string> Outcomes { get; set; } = [];

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// One thing the model thinks a person should look at, with its reason and how sure it is. A suggestion, not an issue:
/// it does not count anywhere until a person accepts it.
/// </summary>
public class AiReviewFinding
{
    public const int SelectorMaxLength = 1000;
    public const int ExcerptMaxLength = 1000;
    public const int ProblemMaxLength = 1000;
    public const int SuggestionMaxLength = 1000;

    public long Id { get; set; }

    public Guid RunId { get; set; }

    public Guid ScanId { get; set; }

    public long PageId { get; set; }

    public AiReviewKind Kind { get; set; }

    /// <summary>The element the finding is about; empty for the page's text as a whole.</summary>
    public string? Selector { get; set; }

    /// <summary>What was judged, as read from the page: the link text, the heading, the sentence, the alternative.</summary>
    public required string Excerpt { get; set; }

    /// <summary>The model's reason, in the interface language of the person who asked.</summary>
    public required string Problem { get; set; }

    /// <summary>A better wording, in the page's language; empty when the model gave none.</summary>
    public string? Suggestion { get; set; }

    public AiReviewConfidence Confidence { get; set; }

    /// <summary>The image the model saw, for an alternative-text finding, relative to the evidence store.</summary>
    public string? ImagePath { get; set; }

    public AiReviewFindingStatus Status { get; set; }

    public Guid? ProviderId { get; set; }

    public string? Model { get; set; }

    public Guid? ReviewedById { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>What the worker read on a page for a review. Every text in it is untrusted.</summary>
public sealed record AiReviewContent
{
    public const int TextLimit = 300;
    public const int BlockLimit = 1200;

    public string? Title { get; init; }

    /// <summary>The page's <c>lang</c> as written.</summary>
    public string? Language { get; init; }

    public List<AiReviewImage> Images { get; init; } = [];

    public List<AiReviewControl> Controls { get; init; } = [];

    public List<AiReviewHeading> Headings { get; init; } = [];

    public List<AiReviewField> Fields { get; init; } = [];

    /// <summary>The page's paragraphs and list items in reading order, for plain language.</summary>
    public List<string> Text { get; init; } = [];
}

/// <summary>An image with a text alternative to judge, the file the worker took of it and what surrounds it.</summary>
public sealed record AiReviewImage(
    string Selector,
    string Alt,
    string? ImagePath,
    string? Control,
    string? ControlText,
    string? Caption,
    string? Heading,
    string? NearbyText);

/// <summary>A link or button with its name, where it goes and the text around it.</summary>
/// <param name="Kind"><c>link</c> or <c>button</c>.</param>
public sealed record AiReviewControl(string Selector, string Kind, string Name, string? Target, string? Context);

public sealed record AiReviewHeading(string Selector, int Level, string Text, string? Following);

/// <param name="Type">As in the page inventory: <c>input:email</c>, <c>select</c>, <c>textarea</c> …</param>
public sealed record AiReviewField(string Selector, string Type, string Label, string? Context);

/// <summary>Which kinds of review the installation offers. All are on until an administrator switches one off.</summary>
public class AiReviewSettings
{
    public bool AltText { get; set; } = true;

    public bool Links { get; set; } = true;

    public bool Headings { get; set; } = true;

    public bool PlainLanguage { get; set; } = true;

    public bool IsOn(AiReviewKind kind) => kind switch
    {
        AiReviewKind.AltText => AltText,
        AiReviewKind.Links => Links,
        AiReviewKind.Headings => Headings,
        _ => PlainLanguage,
    };
}
