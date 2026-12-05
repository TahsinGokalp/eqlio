using System.Text.RegularExpressions;
using Eqlio.Core.Localization;

namespace Eqlio.Tests.Localization;

/// <summary>The .NET code, the web interface and the toolbar offer the same languages.</summary>
public partial class InterfaceLanguagesTests
{
    [Fact]
    public void The_web_interface_offers_the_same_languages()
    {
        var i18n = File.ReadAllText(Path.Combine(RepositoryRoot(), "web", "src", "i18n.ts"));
        var codes = LocaleCode().Matches(i18n).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(InterfaceLanguages.All, codes);

        var directories = Directory.GetDirectories(Path.Combine(RepositoryRoot(), "web", "src", "locales"))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal);
        Assert.Equal(InterfaceLanguages.All.Order(StringComparer.Ordinal), directories);
    }

    [Fact]
    public void The_toolbar_offers_the_same_languages()
    {
        var settings = File.ReadAllText(Path.Combine(RepositoryRoot(), "toolbar", "src", "settings.ts"));
        var list = ToolbarLangs().Match(settings);
        Assert.True(list.Success, "LANGS was not found in toolbar/src/settings.ts.");
        var codes = Regex.Matches(list.Groups[1].Value, @"'([\w-]+)'").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(InterfaceLanguages.All, codes);
    }

    [Fact]
    public void Every_language_has_a_culture_and_others_fall_back_to_english()
    {
        Assert.Equal("en", InterfaceLanguages.All[0]);
        Assert.Equal(InterfaceLanguages.All.Count, InterfaceLanguages.All.Distinct().Count());
        Assert.All(InterfaceLanguages.All, language =>
        {
            Assert.True(InterfaceLanguages.IsSupported(language));
            Assert.Equal(language, InterfaceLanguages.Culture(language).TwoLetterISOLanguageName);
        });
        Assert.False(InterfaceLanguages.IsSupported("es"));
        Assert.False(InterfaceLanguages.IsSupported(null));
        Assert.Equal("en", InterfaceLanguages.OrDefault("es"));
        Assert.Equal("en-GB", InterfaceLanguages.Culture("es").Name);
    }

    [GeneratedRegex(@"\{\s*code:\s*'([\w-]+)'")]
    private static partial Regex LocaleCode();

    [GeneratedRegex(@"export const LANGS = \[([^\]]*)\]")]
    private static partial Regex ToolbarLangs();

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
