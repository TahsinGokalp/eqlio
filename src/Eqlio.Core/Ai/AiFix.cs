namespace Eqlio.Core.Ai;

/// <summary>How the rule engine judged a suggested fix in the isolated check page.</summary>
public enum FixCheckStatus
{
    /// <summary>Waiting for the worker.</summary>
    Pending,

    /// <summary>The original element fails the rule on its own and the fix passes it.</summary>
    Passed,

    /// <summary>The fix still fails the rule.</summary>
    Failed,

    /// <summary>The engine could not decide on the fix: a person has to check it.</summary>
    Inconclusive,

    /// <summary>The rule does not apply to the fix (for example the element was replaced by another kind).</summary>
    NotApplicable,

    /// <summary>The original element does not fail the rule on its own, so the check cannot show the fix works.</summary>
    NotReproduced,

    /// <summary>The check did not run, or did not finish in time.</summary>
    NotChecked,
}

/// <summary>
/// A model's suggested fix for an element, with the result of checking it against the same rule in an isolated page.
/// Kept so the same question is not asked twice: it is keyed like <see cref="AiExplanation"/> by the rule, the
/// element's signature, the language, the model and the rule engine's version. A fix is only shown; it is never applied to anything.
/// </summary>
public class AiFix
{
    public const int RuleIdMaxLength = 128;
    public const int HtmlMaxLength = 8000;
    public const int RationaleMaxLength = 4000;
    public const int MessageMaxLength = 2000;

    public Guid Id { get; set; }

    public required string RuleId { get; set; }

    /// <summary>The SHA-256, in hexadecimal, of the element's selector and HTML as sent to the model.</summary>
    public required string ElementSignature { get; set; }

    /// <summary>The language the rationale is written in: <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>.</summary>
    public required string Language { get; set; }

    /// <summary>The provider that wrote it; deleting the provider deletes its fixes.</summary>
    public Guid ProviderId { get; set; }

    public required string Model { get; set; }

    /// <summary>
    /// The version of the rule engine whose rule catalog the element was checked with; a new engine version asks
    /// again, because its rule texts and checks may have changed. Empty when unknown.
    /// </summary>
    public string EngineVersion { get; set; } = string.Empty;

    /// <summary>The version of the prompt; a new version asks again rather than reuse older answers.</summary>
    public int PromptVersion { get; set; }

    /// <summary>The element's HTML as sent to the model: the "before" of the fix.</summary>
    public required string OriginalHtml { get; set; }

    /// <summary>The suggested HTML: the "after" of the fix.</summary>
    public required string FixedHtml { get; set; }

    /// <summary>The model's short reason for the change.</summary>
    public required string Rationale { get; set; }

    /// <summary>The model says the fix holds wording it had to guess (for example a text alternative).</summary>
    public bool ModelAsksForReview { get; set; }

    /// <summary>1 for the first suggestion; 2 when the first did not pass and the model was asked once more.</summary>
    public int Attempt { get; set; } = 1;

    public FixCheckStatus CheckStatus { get; set; }

    /// <summary>The engine's message about the fix when it did not pass, in English.</summary>
    public string? CheckMessage { get; set; }

    /// <summary>The version of the rule engine that checked the fix.</summary>
    public string? CheckEngineVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }
}
