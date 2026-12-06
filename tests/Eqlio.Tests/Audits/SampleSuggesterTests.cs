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
    public void Italian_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.it/", "Home", 0),
            new("https://example.it/area-riservata", "Accedi", 1),
            new("https://example.it/contatti", "Contattaci", 1),
            new("https://example.it/cerca", "Risultati della ricerca", 1),
            new("https://example.it/mappa-del-sito", "Mappa del sito", 1),
            new("https://example.it/aiuto", "Domande frequenti", 1),
            new("https://example.it/note-legali", "Note legali", 1),
            new("https://example.it/info/pagina-12", "Dichiarazione di accessibilità", 2),
            new("https://example.it/iscrizione", "Modulo di iscrizione", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.it/area-riservata", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.it/contatti", Of(SamplePageType.Contact));
        Assert.Equal("https://example.it/cerca", Of(SamplePageType.Search));
        Assert.Equal("https://example.it/mappa-del-sito", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.it/aiuto", Of(SamplePageType.Help));
        Assert.Equal("https://example.it/note-legali", Of(SamplePageType.Legal));
        Assert.Equal("https://example.it/info/pagina-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.it/iscrizione", Of(SamplePageType.Form));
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
    public void Polish_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.pl/", "Strona główna", 0),
            new("https://example.pl/logowanie", "Zaloguj się", 1),
            new("https://example.pl/kontakt", "Kontakt z nami", 1),
            new("https://example.pl/szukaj", "Wyniki wyszukiwania", 1),
            new("https://example.pl/mapa-strony", "Mapa strony", 1),
            new("https://example.pl/pomoc", "Najczęściej zadawane pytania", 1),
            new("https://example.pl/polityka-prywatnosci", "Polityka prywatności", 1),
            new("https://example.pl/informacje/strona-12", "Deklaracja dostępności", 2),
            new("https://example.pl/e-urzad/sprawa-7", "Złóż wniosek", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.pl/logowanie", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.pl/kontakt", Of(SamplePageType.Contact));
        Assert.Equal("https://example.pl/szukaj", Of(SamplePageType.Search));
        Assert.Equal("https://example.pl/mapa-strony", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.pl/pomoc", Of(SamplePageType.Help));
        Assert.Equal("https://example.pl/polityka-prywatnosci", Of(SamplePageType.Legal));
        Assert.Equal("https://example.pl/informacje/strona-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.pl/e-urzad/sprawa-7", Of(SamplePageType.Form));
    }

    [Fact]
    public void Dutch_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.nl/", "Home", 0),
            new("https://example.nl/inloggen", "Inloggen", 1),
            new("https://example.nl/contact", "Neem contact op", 1),
            new("https://example.nl/zoeken", "Zoekresultaten", 1),
            new("https://example.nl/sitekaart", "Sitekaart", 1),
            new("https://example.nl/hulp", "Veelgestelde vragen", 1),
            new("https://example.nl/privacyverklaring", "Privacyverklaring", 1),
            new("https://example.nl/info/pagina-12", "Toegankelijkheidsverklaring", 2),
            new("https://example.nl/aanvragen", "Aanvraagformulier", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.nl/inloggen", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.nl/contact", Of(SamplePageType.Contact));
        Assert.Equal("https://example.nl/zoeken", Of(SamplePageType.Search));
        Assert.Equal("https://example.nl/sitekaart", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.nl/hulp", Of(SamplePageType.Help));
        Assert.Equal("https://example.nl/privacyverklaring", Of(SamplePageType.Legal));
        Assert.Equal("https://example.nl/info/pagina-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.nl/aanvragen", Of(SamplePageType.Form));
    }

    [Fact]
    public void Portuguese_addresses_and_titles_are_recognised()
    {
        SampleCandidate[] site =
        [
            new("https://example.pt/", "Início", 0),
            new("https://example.pt/iniciar-sessao", "Iniciar sessão", 1),
            new("https://example.pt/contactos", "Contactos", 1),
            new("https://example.pt/pesquisa", "Resultados da pesquisa", 1),
            new("https://example.pt/mapa-do-site", "Mapa do sítio", 1),
            new("https://example.pt/ajuda", "Perguntas frequentes", 1),
            new("https://example.pt/termos-e-condicoes", "Termos e condições", 1),
            new("https://example.pt/info/pagina-12", "Declaração de acessibilidade", 2),
            new("https://example.pt/inscricao", "Formulário de inscrição", 1),
        ];
        var suggestion = SampleSuggester.Suggest(site, seed: 1, randomCount: 0);
        string Of(SamplePageType type) => suggestion.Pages.Single(p => p.PageType == type).Url;

        Assert.Equal("https://example.pt/iniciar-sessao", Of(SamplePageType.SignIn));
        Assert.Equal("https://example.pt/contactos", Of(SamplePageType.Contact));
        Assert.Equal("https://example.pt/pesquisa", Of(SamplePageType.Search));
        Assert.Equal("https://example.pt/mapa-do-site", Of(SamplePageType.Sitemap));
        Assert.Equal("https://example.pt/ajuda", Of(SamplePageType.Help));
        Assert.Equal("https://example.pt/termos-e-condicoes", Of(SamplePageType.Legal));
        Assert.Equal("https://example.pt/info/pagina-12", Of(SamplePageType.AccessibilityStatement));
        Assert.Equal("https://example.pt/inscricao", Of(SamplePageType.Form));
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
