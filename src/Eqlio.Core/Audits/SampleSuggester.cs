using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Eqlio.Core.Audits;

/// <summary>A page a scan found that may go into a sample.</summary>
/// <param name="Depth">Links followed from the start page to reach it (0 for the start page).</param>
/// <param name="IsDocument">The address answered with something other than an HTML page, such as a PDF.</param>
/// <param name="IsSignIn">The scanner took the address for the site's sign-in page.</param>
public sealed record SampleCandidate(string Url, string? Title, int Depth, bool IsDocument = false, bool IsSignIn = false);

/// <summary>A page the suggestion puts in the sample.</summary>
public sealed record SuggestedPage(string Url, string? Title, SamplePageType PageType, SamplePageReason Reason);

/// <summary>The suggested sample, and the page types no page was found for.</summary>
public sealed record SampleSuggestion(IReadOnlyList<SuggestedPage> Pages, IReadOnlyList<SamplePageType> Missing);

/// <summary>
/// Suggests an audit sample from the pages of a scan: a page for each key page type, found by words in its address
/// and title, one page of each section of the site, and pages picked at random from the rest.
/// </summary>
/// <remarks>
/// The suggestion only depends on the candidates and the seed, not on their order: the random pages are the ones whose
/// hash of seed and address is smallest, so the same seed on the same scan gives the same pages on any machine.
/// </remarks>
public static class SampleSuggester
{
    public const int DefaultRandomCount = 5;
    public const int MaxRandomCount = 50;

    /// <summary>At most this many section pages are suggested, from the sections with the shortest addresses.</summary>
    public const int MaxServicePages = 10;

    /// <summary>The page types every sample should have a page for, in the order they are listed.</summary>
    public static readonly IReadOnlyList<SamplePageType> KeyTypes =
    [
        SamplePageType.Home,
        SamplePageType.SignIn,
        SamplePageType.Contact,
        SamplePageType.Search,
        SamplePageType.Sitemap,
        SamplePageType.Help,
        SamplePageType.Legal,
        SamplePageType.AccessibilityStatement,
        SamplePageType.Service,
        SamplePageType.Form,
        SamplePageType.Document,
    ];

    // Words in English, Turkish, German, French, Spanish, Dutch, Portuguese, Italian and Polish, without their special letters and accents (see Fold).
    private static readonly IReadOnlyDictionary<SamplePageType, string[]> Words = new Dictionary<SamplePageType, string[]>
    {
        [SamplePageType.AccessibilityStatement] =
        [
            "accessibility", "accessibility statement", "a11y", "erisilebilirlik", "erisilebilirlik beyani",
            "barrierefreiheit", "erklarung zur barrierefreiheit",
            "accessibilite", "declaration d accessibilite",
            "accesibilidad", "declaracion de accesibilidad",
            "accessibilita", "dichiarazione di accessibilita",
            "toegankelijkheid", "toegankelijkheidsverklaring",
            "acessibilidade", "declaracao de acessibilidade",
            "dostepnosc", "dostepnosci", "deklaracja dostepnosci",
        ],
        [SamplePageType.SignIn] = ["login", "log in", "signin", "sign in", "giris", "giris yap", "oturum ac", "anmelden", "anmeldung", "einloggen", "connexion", "se connecter", "identification", "iniciar sesion", "acceso", "acceder", "identificarse", "accedi", "accesso", "area riservata", "inloggen", "aanmelden", "inlog", "iniciar sessao", "autenticacao", "entrar", "area reservada", "logowanie", "zaloguj", "zaloguj sie"],
        [SamplePageType.Contact] = ["contact", "contact us", "iletisim", "bize ulasin", "kontakt", "kontaktformular", "contactez nous", "nous contacter", "contacto", "contactar", "contactenos", "contatti", "contattaci", "contatto", "contactformulier", "neem contact op", "contactos", "contacte nos", "fale connosco", "kontakt z nami", "skontaktuj sie", "formularz kontaktowy", "dane kontaktowe"],
        [SamplePageType.Search] = ["search", "arama", "suche", "suchergebnisse", "recherche", "rechercher", "resultats de recherche", "buscar", "busqueda", "resultados de busqueda", "cerca", "ricerca", "risultati della ricerca", "zoeken", "zoekresultaten", "pesquisa", "pesquisar", "resultados da pesquisa", "szukaj", "wyszukaj", "wyszukiwanie", "wyniki wyszukiwania"],
        [SamplePageType.Sitemap] = ["sitemap", "site map", "site haritasi", "seitenubersicht", "seitenuebersicht", "plan du site", "mapa del sitio", "mapa web", "mappa del sito", "mappa sito", "sitekaart", "siteoverzicht", "mapa do site", "mapa do sitio", "mapa strony", "mapa witryny", "mapa serwisu"],
        [SamplePageType.Help] = ["help", "faq", "support", "yardim", "sss", "destek", "sik sorulan sorular", "hilfe", "haufige fragen", "aide", "assistance", "questions frequentes", "foire aux questions", "ayuda", "soporte", "preguntas frecuentes", "aiuto", "assistenza", "domande frequenti", "supporto", "hulp", "ondersteuning", "veelgestelde vragen", "klantenservice", "ajuda", "apoio", "apoio ao cliente", "perguntas frequentes", "pomoc", "wsparcie", "najczestsze pytania", "czeste pytania", "najczesciej zadawane pytania"],
        [SamplePageType.Legal] =
        [
            "privacy", "privacy policy", "terms", "terms of use", "legal", "cookies", "cookie policy", "imprint",
            "gizlilik", "kvkk", "kullanim kosullari", "cerez", "cerez politikasi", "yasal",
            "impressum", "datenschutz", "datenschutzerklarung", "agb", "nutzungsbedingungen",
            "mentions legales", "confidentialite", "politique de confidentialite", "donnees personnelles", "cgu", "cgv",
            "conditions generales", "conditions d utilisation",
            "aviso legal", "privacidad", "politica de privacidad", "politica de cookies", "terminos", "terminos y condiciones",
            "condiciones de uso", "proteccion de datos",
            "note legali", "informativa privacy", "informativa sulla privacy", "informativa cookie", "termini",
            "termini e condizioni", "condizioni d uso", "condizioni di utilizzo", "protezione dei dati",
            "privacyverklaring", "privacybeleid", "cookiebeleid", "cookieverklaring", "voorwaarden", "algemene voorwaarden",
            "gebruiksvoorwaarden", "disclaimer", "colofon", "juridisch",
            "privacidade", "politica de privacidade", "termos", "termos e condicoes", "termos de utilizacao",
            "protecao de dados", "informacao legal", "avisos legais",
            "polityka prywatnosci", "prywatnosc", "regulamin", "polityka cookies", "ochrona danych",
            "ochrona danych osobowych", "rodo", "nota prawna", "informacje prawne", "warunki korzystania",
        ],
        [SamplePageType.Form] =
        [
            "form", "apply", "application", "register", "signup", "sign up", "subscribe", "newsletter", "booking",
            "basvuru", "basvuru formu", "kayit", "kayit ol", "abone ol", "rezervasyon",
            "formular", "antrag", "registrieren", "bewerbung",
            "formulaire", "inscription", "s inscrire", "candidature", "reservation", "abonnement", "s abonner",
            "formulario", "solicitud", "registro", "registrarse", "suscribirse", "suscripcion", "reserva",
            "modulo", "richiesta", "registrazione", "registrati", "iscrizione", "iscriviti", "prenotazione", "prenota",
            "formulier", "aanvraag", "aanvragen", "registreren", "inschrijven", "abonneren", "nieuwsbrief", "reserveren", "solliciteren",
            "candidatura", "inscricao", "registo", "registar", "subscrever", "subscricao", "marcacao",
            "formularz", "wniosek", "rejestracja", "zarejestruj", "zarejestruj sie", "zapisz sie", "subskrypcja", "rezerwacja", "zgloszenie", "zloz wniosek",
        ],
    };

    // The order types are matched in: a page that fits several gets the first, so an accessibility statement under
    // "legal" counts as the statement, and a contact form as the contact page.
    private static readonly SamplePageType[] MatchOrder =
    [
        SamplePageType.AccessibilityStatement,
        SamplePageType.SignIn,
        SamplePageType.Contact,
        SamplePageType.Search,
        SamplePageType.Sitemap,
        SamplePageType.Help,
        SamplePageType.Legal,
        SamplePageType.Form,
    ];

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".odt", ".rtf", ".xls", ".xlsx", ".ods", ".ppt", ".pptx", ".odp", ".epub",
    };

    private static readonly HashSet<string> SearchParameters = new(StringComparer.OrdinalIgnoreCase) { "q", "s", "query", "search" };

    public static SampleSuggestion Suggest(IEnumerable<SampleCandidate> candidates, int seed, int randomCount)
    {
        var all = candidates
            .GroupBy(c => c.Url, StringComparer.Ordinal)
            .Select(g => g.First())
            .OrderBy(c => c.Url, StringComparer.Ordinal)
            .ToList();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var pages = new List<SuggestedPage>();
        var missing = new List<SamplePageType>();

        void Take(SampleCandidate page, SamplePageType type, SamplePageReason reason)
        {
            used.Add(page.Url);
            pages.Add(new SuggestedPage(page.Url, page.Title, type, reason));
        }

        // Home: the start page, or else the shallowest page at the root.
        var home = all.Where(c => c.Depth == 0 && !c.IsDocument && !c.IsSignIn).OrderBy(c => c.Url.Length).FirstOrDefault()
            ?? all.Where(c => !c.IsDocument && PathOf(c.Url) == "/").OrderBy(c => c.Depth).FirstOrDefault();
        if (home is not null)
        {
            Take(home, SamplePageType.Home, SamplePageReason.Suggested);
        }

        var pageCandidates = all.Where(c => !c.IsDocument).ToList();
        var byType = new Dictionary<SamplePageType, SampleCandidate>();
        foreach (var type in MatchOrder)
        {
            var best = pageCandidates
                .Where(c => !used.Contains(c.Url))
                .Select(c => (Page: c, Rank: Rank(c, type)))
                .Where(x => x.Rank > 0)
                .OrderByDescending(x => x.Rank)
                .ThenBy(x => x.Page.Depth)
                .ThenBy(x => x.Page.Url.Length)
                .ThenBy(x => x.Page.Url, StringComparer.Ordinal)
                .Select(x => x.Page)
                .FirstOrDefault();
            if (best is not null)
            {
                byType[type] = best;
                used.Add(best.Url);
            }
        }

        foreach (var type in KeyTypes)
        {
            switch (type)
            {
                case SamplePageType.Home:
                    if (home is null)
                    {
                        missing.Add(type);
                    }

                    break;
                case SamplePageType.Service:
                    var sections = pageCandidates
                        .Where(c => !used.Contains(c.Url) && Section(c.Url) is not null)
                        .GroupBy(c => Section(c.Url)!, StringComparer.Ordinal)
                        .Select(g => g.OrderBy(c => c.Depth).ThenBy(c => c.Url.Length).ThenBy(c => c.Url, StringComparer.Ordinal).First())
                        .OrderBy(c => c.Depth)
                        .ThenBy(c => c.Url.Length)
                        .ThenBy(c => c.Url, StringComparer.Ordinal)
                        .Take(MaxServicePages)
                        .ToList();
                    foreach (var section in sections)
                    {
                        Take(section, SamplePageType.Service, SamplePageReason.Suggested);
                    }

                    if (sections.Count == 0)
                    {
                        missing.Add(type);
                    }

                    break;
                case SamplePageType.Document:
                    var document = all
                        .Where(c => !used.Contains(c.Url) && (c.IsDocument || IsDocumentAddress(c.Url)))
                        .OrderBy(c => c.Depth)
                        .ThenBy(c => c.Url.Length)
                        .ThenBy(c => c.Url, StringComparer.Ordinal)
                        .FirstOrDefault();
                    if (document is null)
                    {
                        missing.Add(type);
                    }
                    else
                    {
                        Take(document, type, SamplePageReason.Suggested);
                    }

                    break;
                default:
                    if (byType.TryGetValue(type, out var match))
                    {
                        pages.Add(new SuggestedPage(match.Url, match.Title, type, SamplePageReason.Suggested));
                    }
                    else
                    {
                        missing.Add(type);
                    }

                    break;
            }
        }

        var random = pageCandidates
            .Where(c => !used.Contains(c.Url) && !c.IsSignIn)
            .OrderBy(c => Draw(seed, c.Url))
            .ThenBy(c => c.Url, StringComparer.Ordinal)
            .Take(Math.Clamp(randomCount, 0, MaxRandomCount));
        foreach (var page in random)
        {
            Take(page, SamplePageType.Other, SamplePageReason.Random);
        }

        return new SampleSuggestion(pages, missing);
    }

    /// <summary>How well a page fits a type: 3 for its address, 2 for its title, 0 for not at all.</summary>
    private static int Rank(SampleCandidate page, SamplePageType type)
    {
        if (type == SamplePageType.SignIn && page.IsSignIn)
        {
            return 4;
        }

        if (type == SamplePageType.Search && Query(page.Url).Any(SearchParameters.Contains))
        {
            return 3;
        }

        var words = Words[type];
        if (words.Any(word => Contains(Fold(PathOf(page.Url)), word)))
        {
            return 3;
        }

        return page.Title is { } title && words.Any(word => Contains(Fold(title), word)) ? 2 : 0;
    }

    /// <summary>Whether <paramref name="text"/> has the words of <paramref name="phrase"/> next to each other.</summary>
    private static bool Contains(string text, string phrase)
    {
        var pattern = "(^|[^a-z0-9])" + string.Join("[^a-z0-9]?", phrase.Split(' ').Select(Regex.Escape)) + "($|[^a-z0-9])";
        return Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
    }

    /// <summary>Lower case, Turkish, German, French, Spanish, Dutch, Portuguese, Italian and Polish letters as plain Latin ones, percent-encoding decoded.</summary>
    internal static string Fold(string text)
    {
        var decoded = Uri.UnescapeDataString(text);
        var builder = new StringBuilder(decoded.Length);
        foreach (var ch in decoded.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(ch switch
            {
                'ı' or 'I' or 'İ' => 'i',
                'ß' => 's',
                'ł' or 'Ł' => 'l',
                _ => char.ToLowerInvariant(ch),
            });
        }

        return builder.ToString();
    }

    private static string PathOf(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url;

    private static IEnumerable<string> Query(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
            ? uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=')[0])
            : [];

    /// <summary>The first segment of the page's path, or null for a page at the root.</summary>
    private static string? Section(string url)
    {
        var segment = PathOf(url).Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return segment is null || IsDocumentAddress(url) ? null : segment.ToLowerInvariant();
    }

    private static bool IsDocumentAddress(string url) => DocumentExtensions.Contains(Path.GetExtension(PathOf(url)));

    /// <summary>A number that only depends on the seed and the address.</summary>
    private static ulong Draw(int seed, string url) =>
        BitConverter.ToUInt64(SHA256.HashData(Encoding.UTF8.GetBytes(seed.ToString(CultureInfo.InvariantCulture) + "\n" + url)), 0);
}
