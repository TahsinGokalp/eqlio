namespace Eqlio.Core.Ai.Summary;

/// <summary>
/// A model's summary of one scan in one language, for managers: the most important issues, the groups of users most
/// affected, the three fixes that gain the most and what changed since the scan before. It is kept with the scan,
/// one per language, and replaced when asked for again. It was checked before it was stored: every number in it
/// appears in <see cref="Facts"/>, and it makes no claim of conformance.
/// </summary>
public class ScanSummary
{
    public const int TextMaxLength = 6000;

    public Guid Id { get; set; }

    /// <summary>The scan summarised; deleting the scan deletes its summaries.</summary>
    public Guid ScanId { get; set; }

    /// <summary>The language it is written in: <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>.</summary>
    public required string Language { get; set; }

    public required string Text { get; set; }

    /// <summary>The provider that wrote it; empty once the provider is deleted.</summary>
    public Guid? ProviderId { get; set; }

    public required string Model { get; set; }

    /// <summary>The version of the prompt it was written with.</summary>
    public int PromptVersion { get; set; }

    /// <summary>The structured data sent to the model, as JSON: the only input it had, and what its numbers were checked against.</summary>
    public required string Facts { get; set; }

    /// <summary>How many answers were asked for until one passed the checks.</summary>
    public int Attempts { get; set; }

    /// <summary>Who asked for it; empty once the account is deleted.</summary>
    public Guid? RequestedById { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
