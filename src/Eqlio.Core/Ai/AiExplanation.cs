namespace Eqlio.Core.Ai;

/// <summary>
/// A model's explanation of a rule failing on an element, kept so the same question is not asked twice. It is keyed
/// by the rule, the element's signature (a hash of exactly what was sent about the element), the language and the
/// model, so issues that share all four share the explanation.
/// </summary>
public class AiExplanation
{
    public const int RuleIdMaxLength = 128;
    public const int TextMaxLength = 20_000;

    public long Id { get; set; }

    public required string RuleId { get; set; }

    /// <summary>The SHA-256, in hexadecimal, of the element's selector and HTML as sent to the model.</summary>
    public required string ElementSignature { get; set; }

    /// <summary>The language the explanation is written in: <c>en</c>, <c>tr</c> or <c>de</c>.</summary>
    public required string Language { get; set; }

    /// <summary>The provider that wrote it; deleting the provider deletes its explanations.</summary>
    public Guid ProviderId { get; set; }

    public required string Model { get; set; }

    /// <summary>The version of the prompt; a new version asks again rather than reuse older answers.</summary>
    public int PromptVersion { get; set; }

    public required string Text { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
