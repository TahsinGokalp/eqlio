using System.Collections.Frozen;
using System.Text.Json;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits.France;

/// <summary>One test of an RGAA criterion, in the referential's French wording.</summary>
/// <param name="Number">Topic, criterion and test, as in <c>1.1.1</c>.</param>
/// <param name="Text">The test's question.</param>
/// <param name="Conditions">The conditions the question lists, if any.</param>
public sealed record RgaaTest(string Number, string Text, IReadOnlyList<string>? Conditions = null);

/// <summary>One criterion of the RGAA, with its tests and the WCAG success criteria it maps to.</summary>
/// <param name="Number">Topic and criterion, as in <c>1.1</c>.</param>
/// <param name="Title">The criterion's question in French.</param>
/// <param name="Wcag">The WCAG success criteria the referential gives for it, in its order.</param>
public sealed record RgaaCriterion(string Number, string Title, IReadOnlyList<string> Wcag, IReadOnlyList<RgaaTest> Tests)
{
    /// <summary>The topic's number, as in <c>1</c> for <c>1.1</c>.</summary>
    public int Topic => int.Parse(Number[..Number.IndexOf('.')], System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>How an audit addresses the criterion: <c>RGAA-1.1</c>.</summary>
    public string Key => Rgaa.KeyPrefix + Number;
}

/// <summary>A topic (thématique) of the RGAA.</summary>
public sealed record RgaaTopic(int Number, string Title, IReadOnlyList<RgaaCriterion> Criteria);

/// <summary>
/// France's Référentiel général d'amélioration de l'accessibilité (RGAA) as data: its topics, criteria and tests in
/// French, with the WCAG success criteria each criterion maps to, as published by the French government under the
/// Licence Ouverte 2.0 (see <c>docs/rgaa.md</c>). The file is <c>web/src/rgaa/criteria.json</c>, shared with the
/// interface.
/// </summary>
public static class Rgaa
{
    /// <summary>The prefix of the numbers an audit gives the criteria, as in <c>RGAA-1.1</c>.</summary>
    public const string KeyPrefix = "RGAA-";

    /// <summary>The prefix of the rule engine's tags that name a test of the RGAA, as in <c>RGAA-1.1.1</c>.</summary>
    public const string EngineTagPrefix = "RGAA-";

    /// <summary>The WCAG level the criteria cover.</summary>
    public const string WcagLevel = "AA";

    private static readonly Lazy<RgaaFile> File = new(Load);

    private static readonly Lazy<FrozenDictionary<string, RgaaCriterion>> ByKey =
        new(() => Topics.SelectMany(t => t.Criteria).ToFrozenDictionary(c => c.Key, StringComparer.Ordinal));

    private static readonly Lazy<FrozenDictionary<string, RgaaCriterion>> ByTest =
        new(() => Topics.SelectMany(t => t.Criteria).SelectMany(c => c.Tests.Select(test => (test.Number, c)))
            .ToFrozenDictionary(p => p.Number, p => p.c, StringComparer.Ordinal));

    /// <summary>The version of the referential, as in <c>4.1.2</c>.</summary>
    public static string Version => File.Value.Version;

    /// <summary>The day the version was published.</summary>
    public static string Published => File.Value.Published;

    /// <summary>The day Eqlio last checked the version and its sources.</summary>
    public static string Checked => File.Value.Checked;

    /// <summary>The WCAG version the referential's criteria refer to.</summary>
    public static string WcagVersion => File.Value.WcagVersion;

    /// <summary>The published criteria and tests.</summary>
    public static string SourceUrl => File.Value.Source;

    /// <summary>The licence the text is published under.</summary>
    public static string Licence => File.Value.Licence;

    public static string LicenceUrl => File.Value.LicenceUrl;

    /// <summary>The attribution the licence asks for, in French.</summary>
    public static string Attribution => File.Value.Attribution;

    public static IReadOnlyList<RgaaTopic> Topics => File.Value.Topics;

    /// <summary>Every criterion, in the referential's order.</summary>
    public static IReadOnlyList<RgaaCriterion> Criteria => [.. Topics.SelectMany(t => t.Criteria)];

    /// <summary>The criterion an audit addresses as <paramref name="key"/> (<c>RGAA-1.1</c>), if there is one.</summary>
    public static RgaaCriterion? Find(string key) => ByKey.Value.GetValueOrDefault(key);

    /// <summary>The criterion a test (<c>1.1.1</c>) belongs to, if the referential has the test.</summary>
    public static RgaaCriterion? ForTest(string test) => ByTest.Value.GetValueOrDefault(test);

    /// <summary>Whether a number is an RGAA criterion as an audit addresses it.</summary>
    public static bool IsKey(string number) => number.StartsWith(KeyPrefix, StringComparison.Ordinal) && Find(number) is not null;

    /// <summary>
    /// The criteria a rule of the engine checks part of, from its tags (<c>RGAA-1.1.1</c> names test 1 of criterion
    /// 1.1); tags naming a test the referential does not have are ignored.
    /// </summary>
    public static IEnumerable<RgaaCriterion> FromEngineTags(IEnumerable<string> tags) =>
        tags.Where(t => t.StartsWith(EngineTagPrefix, StringComparison.Ordinal))
            .Select(t => ForTest(t[EngineTagPrefix.Length..]))
            .OfType<RgaaCriterion>()
            .Distinct();

    /// <summary>The engine tags of every test of a criterion.</summary>
    public static IReadOnlyList<string> EngineTags(RgaaCriterion criterion) =>
        [.. criterion.Tests.Select(t => EngineTagPrefix + t.Number)];

    /// <summary>
    /// The items of an audit under the RGAA: each criterion shaped like a WCAG criterion so the checklist can hold its
    /// results. The name is the criterion's French question; there is no level, since the RGAA has none.
    /// </summary>
    public static IReadOnlyList<WcagCriterion> Items => ItemList.Value;

    private static readonly Lazy<IReadOnlyList<WcagCriterion>> ItemList = new(() =>
    [
        .. Criteria.Select(c => new WcagCriterion(
            c.Key,
            string.Empty,
            WcagVersion,
            c.Wcag.Select(WcagCatalog.Find).Any(w => w is { Automation: not WcagAutomation.Manual })
                ? WcagAutomation.Partial
                : WcagAutomation.Manual,
            new Dictionary<string, string> { ["en"] = c.Title, ["fr"] = c.Title })),
    ]);

    private static RgaaFile Load()
    {
        using var stream = typeof(Rgaa).Assembly.GetManifestResourceStream("Eqlio.Rgaa.json")
            ?? throw new InvalidOperationException("The RGAA criteria are not embedded.");
        return JsonSerializer.Deserialize<RgaaFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The RGAA criteria are empty.");
    }

    private sealed record RgaaFile(
        string Version,
        string Published,
        string Checked,
        string WcagVersion,
        string Source,
        string Licence,
        string LicenceUrl,
        string Attribution,
        List<RgaaTopic> Topics);
}
