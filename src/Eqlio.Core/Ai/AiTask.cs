namespace Eqlio.Core.Ai;

/// <summary>The kinds of work Eqlio asks a model to do; each is given its own model.</summary>
public enum AiTask
{
    /// <summary>Explain an issue in plain language.</summary>
    Explain,

    /// <summary>Suggest a fix for the failing code.</summary>
    Fix,

    /// <summary>Suggest a text alternative for an image; needs a model that can see images.</summary>
    AltText,

    /// <summary>Summarise a scan for managers from its counts and comparison; no page content is sent.</summary>
    Summary,

    /// <summary>
    /// Answer questions about a project's results in a chat, reading them with read-only tools; needs a model that can
    /// call tools.
    /// </summary>
    Assistant,

    /// <summary>
    /// Review link and button texts, headings and labels, and plain language on scanned pages; the review of text
    /// alternatives uses the <see cref="AltText"/> model, which can see images.
    /// </summary>
    Review,
}

/// <summary>The model a task uses. A task without one is switched off.</summary>
public class AiTaskModel
{
    public const int ModelMaxLength = 200;

    public AiTask Task { get; set; }

    public Guid ProviderId { get; set; }

    public AiProvider? Provider { get; set; }

    /// <summary>The model id exactly as the provider expects it.</summary>
    public required string Model { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
