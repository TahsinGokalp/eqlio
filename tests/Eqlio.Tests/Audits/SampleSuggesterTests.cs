using Eqlio.Core.Audits;

namespace Eqlio.Tests.Audits;

public class SampleSuggesterTests
{
    private static readonly SampleCandidate[] Site =
    [
        new("https://example.com/", "Home", 0),
        new("https://example.com/giris", "Giriş yap", 1),
        new("https://example.com/kontakt", "Kontakt", 1),
        new("https://example.com/find?q=", "Results", 1),
        new("https://example.com/site-map", "All pages", 1),
        new("https://example.com/faq", "Questions", 1),
        new("https://example.com/legal/privacy", "Privacy", 2),
        new("https://example.com/legal/accessibility-statement", "Accessibility statement", 2),
        new("https://example.com/apply", "Apply now", 1),
        new("https://example.com/files/annual-report.pdf", null, 2, IsDocument: true),
        new("https://example.com/services/loans", "Loans", 1),
        new("https://example.com/services/cards", "Cards", 2),
        new("https://example.com/news/one", "News one", 1),
        new("https://example.com/news/two", "News two", 2),
        new("https://example.com/news/three", "News three", 2),
        new("https://example.com/about", "Erişilebilirlik değil, hakkımızda", 1),
    ];

    [Fact]
    public void Each_key_page_type_is_found_by_its_address_or_title()
    {
        var suggestion = SampleSuggester.Suggest(Site, seed: 7, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.com/", Of(SamplePageType.Home));
        Assert.Equal("https://example.com/giris", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.com/kontakt", Of(SamplePageType.Contact));
        Assert.Equal("https://example.com/find?q=", Of(SamplePageType.Search));
        Assert.Equal("https://example.com/site-map", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.com/faq", Of(SamplePageType.Help));
        Assert.Equal("https://example.com/legal/privacy", Of(SamplePageType.Legal));
        Assert.Equal("https://example.com/legal/accessibility-statement", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.com/apply", Of(SamplePageType.Form));
        Assert.Equal("https://example.com/files/annual-report.pdf", Of(SamplePageType.Document));
        Assert.Empty(suggestion.Missing);
        Assert.All(suggestion.Pages, p => Assert.Equal(SamplePageReason.Suggested, p.Reason));

        // One page per section that has no page yet: services and news (about is at the root's first level too).
        var services = suggestion.Pages.Where(p => p.PageType == SamplePageType.Service).Select(p => p.Url).ToList();
        Assert.Contains("https://example.com/services/loans", services);
        Assert.Contains("https://example.com/news/one", services);
        Assert.DoesNotContain("https://example.com/services/cards", services);
        Assert.Equal(suggestion.Pages.Count, suggestion.Pages.Select(p => p.Url).Distinct().Count());
    }

    [Fact]
    public void French_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.fr/", "Accueil", 0),
            new("https://example.fr/connexion", "Se connecter", 1),
            new("https://example.fr/nous-contacter", "Contact", 1),
            new("https://example.fr/recherche", "Résultats de recherche", 1),
            new("https://example.fr/plan-du-site", "Plan du site", 1),
            new("https://example.fr/aide", "Aide", 1),
            new("https://example.fr/mentions-legales", "Mentions légales", 1),
            new("https://example.fr/infos/page-12", "Déclaration d'accessibilité", 2),
            new("https://example.fr/inscription", "Formulaire d'inscription", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.fr/connexion", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.fr/nous-contacter", Of(SamplePageType.Contact));
        Assert.Equal("https://example.fr/recherche", Of(SamplePageType.Search));
        Assert.Equal("https://example.fr/plan-du-site", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.fr/aide", Of(SamplePageType.Help));
        Assert.Equal("https://example.fr/mentions-legales", Of(SamplePageType.Legal));
        Assert.Equal("https://example.fr/infos/page-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.fr/inscription", Of(SamplePageType.Form));
    }

    [Fact]
    public void Spanish_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.es/", "Inicio", 0),
            new("https://example.es/iniciar-sesion", "Iniciar sesión", 1),
            new("https://example.es/contacto", "Contacto", 1),
            new("https://example.es/buscar", "Resultados de búsqueda", 1),
            new("https://example.es/mapa-del-sitio", "Mapa del sitio", 1),
            new("https://example.es/ayuda", "Preguntas frecuentes", 1),
            new("https://example.es/aviso-legal", "Aviso legal", 1),
            new("https://example.es/info/pagina-12", "Declaración de accesibilidad", 2),
            new("https://example.es/registro", "Formulario de registro", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.es/iniciar-sesion", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.es/contacto", Of(SamplePageType.Contact));
        Assert.Equal("https://example.es/buscar", Of(SamplePageType.Search));
        Assert.Equal("https://example.es/mapa-del-sitio", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.es/ayuda", Of(SamplePageType.Help));
        Assert.Equal("https://example.es/aviso-legal", Of(SamplePageType.Legal));
        Assert.Equal("https://example.es/info/pagina-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.es/registro", Of(SamplePageType.Form));
    }

    [Fact]
    public void The_same_seed_picks_the_same_random_pages_whatever_the_order_and_another_seed_others()
    {
        var pages = Enumerable.Range(1, 60).Select(i => new SampleCandidate($"https://example.com/p/{i}", null, 1)).ToList();
        var first = Random(SampleSuggester.Suggest(pages, seed: 42, randomCount: 5));
        var again = Random(SampleSuggester.Suggest(Enumerable.Reverse(pages), seed: 42, randomCount: 5));
        var other = Random(SampleSuggester.Suggest(pages, seed: 43, randomCount: 5));

        Assert.Equal(5, first.Count);
        Assert.Equal(first, again);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void Types_without_a_page_are_listed_as_missing()
    {
        var suggestion = SampleSuggester.Suggest([new SampleCandidate("https://example.com/", "Home", 0)], seed: 1, randomCount: 5);
        Assert.Single(suggestion.Pages);
        Assert.Equal(SampleSuggester.KeyTypes.Where(t => t != SamplePageType.Home), suggestion.Missing);
    }

    private static List<string> Random(SampleSuggestion suggestion) =>
        suggestion.Pages.Where(p => p.Reason == SamplePageReason.Random).Select(p => p.Url).ToList();
}
