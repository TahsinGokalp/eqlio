namespace Eqlio.Core.SignLanguage;

/// <summary>
/// The sign languages a video can be in, by their ISO 639-3 code, which is also a valid language tag (the
/// <c>lang</c> of the player). Their names are in the interface's language files; the abbreviation is the one the
/// language's own community uses.
/// </summary>
public static class SignLanguages
{
    public static readonly IReadOnlyList<(string Code, string Abbreviation)> All =
    [
        ("tsm", "TİD"),
        ("gsg", "DGS"),
        ("asq", "ÖGS"),
        ("sgg", "DSGS"),
        ("ase", "ASL"),
        ("bfi", "BSL"),
        ("fsl", "LSF"),
        ("ssp", "LSE"),
        ("ise", "LIS"),
        ("dse", "NGT"),
        ("psr", "LGP"),
        ("pso", "PJM"),
        ("ils", "IS"),
    ];

    public static readonly IReadOnlySet<string> Codes = All.Select(l => l.Code).ToHashSet(StringComparer.Ordinal);
}
