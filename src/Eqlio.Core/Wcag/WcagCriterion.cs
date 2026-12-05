namespace Eqlio.Core.Wcag;

/// <summary>How much of a success criterion the rule engine can check.</summary>
public enum WcagAutomation
{
    /// <summary>
    /// The rules check what the criterion asks for on most content. A person still reviews what the engine marks as
    /// needing review and the criterion's exceptions.
    /// </summary>
    Automated,

    /// <summary>The rules find some failures; most of the criterion needs a person.</summary>
    Partial,

    /// <summary>No rule checks the criterion; only a person can test it.</summary>
    Manual,
}

/// <summary>One WCAG success criterion.</summary>
/// <param name="Number">For example <c>1.4.3</c>.</param>
/// <param name="Level"><c>A</c>, <c>AA</c> or <c>AAA</c>.</param>
/// <param name="Version">The WCAG version that introduced it: <c>2.0</c>, <c>2.1</c> or <c>2.2</c>.</param>
/// <param name="RemovedIn">The WCAG version that removed it, if any (4.1.1 Parsing was removed in 2.2).</param>
/// <param name="Names">The short name by language (<c>en</c>, <c>tr</c>, <c>de</c>, <c>fr</c>).</param>
/// <param name="UnderstandingOf">
/// For an audit item that is part of a criterion (a test step), the criterion whose Understanding page it links to.
/// </param>
public sealed record WcagCriterion(
    string Number,
    string Level,
    string Version,
    WcagAutomation Automation,
    IReadOnlyDictionary<string, string> Names,
    string? RemovedIn = null,
    WcagCriterion? UnderstandingOf = null)
{
    /// <summary>The short name in <paramref name="language"/>, in English if there is none.</summary>
    public string Name(string? language) =>
        language is not null && Names.TryGetValue(language, out var name) ? name : Names["en"];

    /// <summary>The rule engine's tag for the criterion, for example <c>wcag143</c>.</summary>
    public string Tag => "wcag" + Number.Replace(".", string.Empty, StringComparison.Ordinal);

    /// <summary>The criterion's page in the WCAG 2.2 Understanding documents; none for an audit item that is not a WCAG criterion.</summary>
    public string? UnderstandingUrl => UnderstandingOf is { } criterion
        ? criterion.UnderstandingUrl
        : RemovedIn is null && Level.Length > 0 ? $"https://www.w3.org/WAI/WCAG22/Understanding/{Slug}" : null;

    /// <summary>The criterion's anchor in the specification: the English name in lower case, words joined by dashes.</summary>
    public string Slug => string.Join('-', new string(Names["en"].ToLowerInvariant()
            .Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-').ToArray())
        .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Whether a project that tests against <paramref name="version"/> at <paramref name="level"/> includes the criterion.</summary>
    public bool AppliesTo(string version, string level) =>
        WcagCatalog.CompareVersions(Version, version) <= 0 &&
        (RemovedIn is null || WcagCatalog.CompareVersions(RemovedIn, version) > 0) &&
        WcagCatalog.LevelRank(Level) <= WcagCatalog.LevelRank(level);
}
