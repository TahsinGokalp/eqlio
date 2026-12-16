using System.Net;
using System.Text;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Localization;
using Eqlio.Core.SignLanguage;

namespace Eqlio.Core.Documents.ContentPages;

/// <summary>The alternatives a content page offers, each with its own page under the short address.</summary>
public enum ContentAlternative
{
    Audio,
    Sign,
    EasyRead,
    FullText,
    LargePrint,
}

/// <summary>A sign-language video as the content page shows it.</summary>
/// <param name="Sources">The addresses of its files with their media types, the one to try first first.</param>
public sealed record ContentPageVideo(string Title, string Language, string? Interpreter, string Transcript, IReadOnlyList<(string Src, string Type)> Sources);

/// <summary>
/// The pages a content page's QR code opens, for phones and their screen readers: one small HTML file each, without
/// a script, cookie or anything loaded from elsewhere. The first page starts with the content's title and the list of
/// its alternatives; each alternative has its own page with a link back. The page's own texts are in the content's
/// language when the interface has it, in English otherwise.
/// </summary>
public static class ContentPageHtml
{
    /// <summary>Nothing runs and nothing loads but the page itself and, for the sign-language page, the video.</summary>
    public const string ContentSecurityPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; media-src 'self'; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    public const string PathPrefix = "/c";

    public static string PathOf(string slug) => $"{PathPrefix}/{slug}";

    /// <summary>The name of an alternative's page under the short address.</summary>
    public static string PathSegment(ContentAlternative alternative) => alternative switch
    {
        ContentAlternative.Audio => "audio",
        ContentAlternative.Sign => "sign-language",
        ContentAlternative.EasyRead => "easy-read",
        ContentAlternative.FullText => "text",
        _ => "large-print",
    };

    /// <summary>The language of the page's own texts.</summary>
    public static string InterfaceLanguage(string language) => InterfaceLanguages.OrDefault(Languages.Primary(language));

    /// <summary>The first page: the title and the alternatives, in the order the list gives them.</summary>
    public static string Choices(ContentPage page, IReadOnlyList<ContentAlternative> alternatives, string? signLanguage)
    {
        var (ui, texts) = TextsFor(page.Language);
        var html = Start(page, ui, texts, page.Title, page.Indexable, large: false);
        html.Append("<main>");
        html.Append($"<h1{Lang(page, ui)}>{E(page.Title)}</h1>");
        if (alternatives.Count == 0)
        {
            html.Append($"<p>{E(texts["empty"])}</p>");
        }
        else
        {
            html.Append($"<nav aria-labelledby=\"choose\"><h2 id=\"choose\">{E(texts["choose"])}</h2><ul class=\"choices\">");
            foreach (var alternative in alternatives)
            {
                var name = texts[Key(alternative)];
                var hint = alternative == ContentAlternative.Sign && signLanguage is not null
                    ? string.Format(InterfaceLanguages.Culture(ui), texts["signHintNamed"], Abbreviation(signLanguage))
                    : texts[Key(alternative) + "Hint"];
                html.Append($"<li><a href=\"{E(PathOf(page.Slug))}/{PathSegment(alternative)}\"><span class=\"name\">{E(name)}</span> <span class=\"hint\">{E(hint)}</span></a></li>");
            }

            html.Append("</ul></nav>");
        }

        html.Append("</main></body></html>");
        return html.ToString();
    }

    /// <summary>The easy-to-read text, the full text or the large-print view.</summary>
    public static string Text(ContentPage page, ContentAlternative alternative, string markdown)
    {
        var (ui, texts) = TextsFor(page.Language);
        var large = alternative == ContentAlternative.LargePrint;
        var html = Start(page, ui, texts, $"{page.Title} – {texts[Key(alternative)]}", page.Indexable, large);
        html.Append("<main>");
        Heading(html, page, ui, texts, alternative);
        html.Append($"<div class=\"text\"{Lang(page, ui)}>");
        foreach (var section in DocumentText.FromMarkdown(markdown).Sections)
        {
            if (!string.IsNullOrWhiteSpace(section.Heading))
            {
                var level = Math.Clamp(section.Level + 1, 2, 6);
                html.Append($"<h{level}>{E(section.Heading)}</h{level}>");
            }

            foreach (var paragraph in section.Text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                html.Append($"<p>{E(paragraph).Replace("\n", "<br>", StringComparison.Ordinal)}</p>");
            }
        }

        html.Append("</div>");
        Back(html, page, texts);
        html.Append("</main></body></html>");
        return html.ToString();
    }

    /// <summary>The sign-language video with its written text.</summary>
    public static string Sign(ContentPage page, ContentPageVideo video)
    {
        var (ui, texts) = TextsFor(page.Language);
        var culture = InterfaceLanguages.Culture(ui);
        var html = Start(page, ui, texts, $"{page.Title} – {texts["sign"]}", page.Indexable, large: false);
        html.Append("<main>");
        Heading(html, page, ui, texts, ContentAlternative.Sign);
        html.Append($"<p>{E(string.Format(culture, texts["signHintNamed"], Abbreviation(video.Language)))}</p>");
        html.Append($"<video controls preload=\"metadata\" playsinline aria-label=\"{E(video.Title)}\">");
        foreach (var (src, type) in video.Sources)
        {
            html.Append($"<source src=\"{E(src)}\" type=\"{E(type)}\">");
        }

        html.Append($"<p>{E(texts["noVideo"])}</p></video>");
        if (!string.IsNullOrWhiteSpace(video.Interpreter))
        {
            html.Append($"<p class=\"hint\">{E(string.Format(culture, texts["interpreter"], video.Interpreter))}</p>");
        }

        html.Append($"<h2>{E(texts["transcript"])}</h2><div class=\"text\"{Lang(page, ui)}>");
        foreach (var paragraph in video.Transcript.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            html.Append($"<p>{E(paragraph).Replace("\n", "<br>", StringComparison.Ordinal)}</p>");
        }

        html.Append("</div>");
        Back(html, page, texts);
        html.Append("</main></body></html>");
        return html.ToString();
    }

    /// <summary>The page for an address that leads nowhere, in the visitor's language.</summary>
    public static string NotFound(string language)
    {
        var ui = InterfaceLanguages.OrDefault(language);
        var texts = Texts[ui];
        return $"<!doctype html><html lang=\"{ui}\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
               $"<meta name=\"robots\" content=\"noindex\"><title>{E(texts["notFound"])}</title><style>{Style}</style></head><body><main>" +
               $"<h1>{E(texts["notFound"])}</h1><p>{E(texts["notFoundText"])}</p></main></body></html>";
    }

    private static StringBuilder Start(ContentPage page, string ui, Dictionary<string, string> texts, string title, bool indexable, bool large)
    {
        var html = new StringBuilder();
        // The page is in the content's language when its texts are; otherwise in the interface language that they are in.
        var lang = Languages.Primary(page.Language) == ui ? page.Language : ui;
        html.Append($"<!doctype html><html lang=\"{E(lang)}\"><head><meta charset=\"utf-8\">");
        html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.Append("<meta name=\"referrer\" content=\"no-referrer\">");
        if (!indexable)
        {
            html.Append("<meta name=\"robots\" content=\"noindex, nofollow\">");
        }

        html.Append($"<title>{E(title)}</title><style>{Style}</style></head>");
        html.Append(large ? "<body class=\"large\">" : "<body>");
        return html;
    }

    private static void Heading(StringBuilder html, ContentPage page, string ui, Dictionary<string, string> texts, ContentAlternative alternative)
    {
        html.Append($"<p class=\"kind\">{E(texts[Key(alternative)])}</p>");
        html.Append($"<h1{Lang(page, ui)}>{E(page.Title)}</h1>");
        html.Append($"<p><a href=\"{E(PathOf(page.Slug))}\">{E(texts["back"])}</a></p>");
    }

    private static void Back(StringBuilder html, ContentPage page, Dictionary<string, string> texts) =>
        html.Append($"<p class=\"back\"><a href=\"{E(PathOf(page.Slug))}\">{E(texts["back"])}</a></p>");

    private static string Lang(ContentPage page, string ui) =>
        Languages.Primary(page.Language) == ui ? string.Empty : $" lang=\"{E(page.Language)}\"";

    private static (string Ui, Dictionary<string, string> Texts) TextsFor(string language)
    {
        var ui = InterfaceLanguage(language);
        return (ui, Texts[ui]);
    }

    private static string Abbreviation(string code) =>
        SignLanguages.All.FirstOrDefault(l => l.Code == code).Abbreviation ?? code;

    private static string Key(ContentAlternative alternative) => alternative switch
    {
        ContentAlternative.Audio => "audio",
        ContentAlternative.Sign => "sign",
        ContentAlternative.EasyRead => "easyRead",
        ContentAlternative.FullText => "fullText",
        _ => "largePrint",
    };

    private static string E(string text) => WebUtility.HtmlEncode(text);

    private const string Style = """
        :root{color-scheme:light dark;--text:#1a1a1a;--muted:#4a4a4a;--background:#ffffff;--panel:#f3f4f6;--border:#6b7280;--link:#0b57d0;--focus:#b3261e}
        @media (prefers-color-scheme:dark){:root{--text:#ececec;--muted:#c4c4c4;--background:#121212;--panel:#1f2328;--border:#9ca3af;--link:#9ec2ff;--focus:#ffb4a9}}
        *{box-sizing:border-box}
        body{margin:0 auto;max-width:44rem;padding:1rem;font:1.125rem/1.6 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif;color:var(--text);background:var(--background);overflow-wrap:anywhere}
        h1{font-size:1.75rem;line-height:1.25;margin:.25rem 0 1rem}
        h2{font-size:1.375rem;line-height:1.3;margin:1.75rem 0 .5rem}
        h3,h4,h5,h6{font-size:1.2rem;line-height:1.3;margin:1.5rem 0 .5rem}
        a{color:var(--link)}
        a:focus-visible{outline:3px solid var(--focus);outline-offset:2px}
        .kind{margin:0;color:var(--muted);font-size:1rem}
        .hint{color:var(--muted)}
        .choices{list-style:none;margin:0;padding:0;display:grid;gap:.75rem}
        .choices a{display:block;min-height:3rem;padding:.75rem 1rem;border:2px solid var(--border);border-radius:.5rem;background:var(--panel);color:var(--text);text-decoration:none}
        .choices a:hover .name{text-decoration:underline}
        .choices .name{display:block;font-weight:700;font-size:1.25rem;color:var(--link)}
        .choices .hint{display:block;font-size:1rem}
        video{display:block;width:100%;max-height:70vh;background:#000;border-radius:.25rem}
        .back{margin-top:2rem}
        body.large{max-width:40rem;font-size:1.75rem;line-height:1.6}
        body.large h1{font-size:2.25rem}
        body.large h2,body.large h3,body.large h4,body.large h5,body.large h6{font-size:2rem}
        body.large .kind{font-size:1.5rem}
        @media (forced-colors:active){.choices a{border-color:LinkText}}
        """;

    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["en"] = new()
        {
            ["choose"] = "Choose a version",
            ["audio"] = "Listen",
            ["audioHint"] = "Audio version with the whole text",
            ["sign"] = "Sign language",
            ["signHint"] = "Video in sign language with its written text",
            ["signHintNamed"] = "Video in sign language ({0}) with its written text",
            ["easyRead"] = "Easy to read",
            ["easyReadHint"] = "Short sentences and everyday words",
            ["fullText"] = "Full text",
            ["fullTextHint"] = "The whole text on the screen",
            ["largePrint"] = "Large print",
            ["largePrintHint"] = "The text in large letters",
            ["back"] = "All versions of this content",
            ["transcript"] = "Written text of the video",
            ["interpreter"] = "Interpreter: {0}",
            ["noVideo"] = "Your browser cannot play this video. Its written text is below.",
            ["empty"] = "No version of this content is available at the moment.",
            ["notFound"] = "Page not found",
            ["notFoundText"] = "This code or address does not lead to a page. The page may have been removed.",
        },
        ["tr"] = new()
        {
            ["choose"] = "Bir sürüm seçin",
            ["audio"] = "Dinle",
            ["audioHint"] = "Metnin tamamıyla birlikte sesli sürüm",
            ["sign"] = "İşaret dili",
            ["signHint"] = "Yazılı metniyle birlikte işaret dili videosu",
            ["signHintNamed"] = "Yazılı metniyle birlikte işaret dili ({0}) videosu",
            ["easyRead"] = "Kolay okunur",
            ["easyReadHint"] = "Kısa cümleler ve günlük sözcükler",
            ["fullText"] = "Tam metin",
            ["fullTextHint"] = "Metnin tamamı ekranda",
            ["largePrint"] = "Büyük punto",
            ["largePrintHint"] = "Metin büyük harflerle",
            ["back"] = "Bu içeriğin bütün sürümleri",
            ["transcript"] = "Videonun yazılı metni",
            ["interpreter"] = "Tercüman: {0}",
            ["noVideo"] = "Tarayıcınız bu videoyu oynatamıyor. Yazılı metni aşağıda.",
            ["empty"] = "Bu içeriğin şu anda hiçbir sürümü yok.",
            ["notFound"] = "Sayfa bulunamadı",
            ["notFoundText"] = "Bu kod ya da adres bir sayfaya götürmüyor. Sayfa kaldırılmış olabilir.",
        },
        ["de"] = new()
        {
            ["choose"] = "Fassung wählen",
            ["audio"] = "Anhören",
            ["audioHint"] = "Hörfassung mit dem ganzen Text",
            ["sign"] = "Gebärdensprache",
            ["signHint"] = "Video in Gebärdensprache mit seinem Text",
            ["signHintNamed"] = "Video in Gebärdensprache ({0}) mit seinem Text",
            ["easyRead"] = "Leichte Sprache",
            ["easyReadHint"] = "Kurze Sätze und einfache Wörter",
            ["fullText"] = "Ganzer Text",
            ["fullTextHint"] = "Der ganze Text auf dem Bildschirm",
            ["largePrint"] = "Großdruck",
            ["largePrintHint"] = "Der Text in großer Schrift",
            ["back"] = "Alle Fassungen dieses Inhalts",
            ["transcript"] = "Text des Videos",
            ["interpreter"] = "Dolmetschung: {0}",
            ["noVideo"] = "Ihr Browser kann dieses Video nicht abspielen. Der Text steht unten.",
            ["empty"] = "Zurzeit gibt es keine Fassung dieses Inhalts.",
            ["notFound"] = "Seite nicht gefunden",
            ["notFoundText"] = "Dieser Code oder diese Adresse führt zu keiner Seite. Die Seite wurde vielleicht entfernt.",
        },
        ["fr"] = new()
        {
            ["choose"] = "Choisir une version",
            ["audio"] = "Écouter",
            ["audioHint"] = "Version audio avec le texte complet",
            ["sign"] = "Langue des signes",
            ["signHint"] = "Vidéo en langue des signes avec son texte écrit",
            ["signHintNamed"] = "Vidéo en langue des signes ({0}) avec son texte écrit",
            ["easyRead"] = "Facile à lire",
            ["easyReadHint"] = "Phrases courtes et mots de tous les jours",
            ["fullText"] = "Texte complet",
            ["fullTextHint"] = "Tout le texte à l’écran",
            ["largePrint"] = "Gros caractères",
            ["largePrintHint"] = "Le texte en grands caractères",
            ["back"] = "Toutes les versions de ce contenu",
            ["transcript"] = "Texte écrit de la vidéo",
            ["interpreter"] = "Interprète : {0}",
            ["noVideo"] = "Votre navigateur ne peut pas lire cette vidéo. Son texte écrit se trouve ci-dessous.",
            ["empty"] = "Aucune version de ce contenu n’est disponible pour le moment.",
            ["notFound"] = "Page introuvable",
            ["notFoundText"] = "Ce code ou cette adresse ne mène à aucune page. La page a peut-être été supprimée.",
        },
        ["es"] = new()
        {
            ["choose"] = "Elija una versión",
            ["audio"] = "Escuchar",
            ["audioHint"] = "Versión en audio con el texto completo",
            ["sign"] = "Lengua de signos",
            ["signHint"] = "Vídeo en lengua de signos con su texto escrito",
            ["signHintNamed"] = "Vídeo en lengua de signos ({0}) con su texto escrito",
            ["easyRead"] = "Lectura fácil",
            ["easyReadHint"] = "Frases cortas y palabras sencillas",
            ["fullText"] = "Texto completo",
            ["fullTextHint"] = "Todo el texto en la pantalla",
            ["largePrint"] = "Letra grande",
            ["largePrintHint"] = "El texto en letra grande",
            ["back"] = "Todas las versiones de este contenido",
            ["transcript"] = "Texto escrito del vídeo",
            ["interpreter"] = "Intérprete: {0}",
            ["noVideo"] = "Su navegador no puede reproducir este vídeo. Su texto escrito está abajo.",
            ["empty"] = "Por ahora no hay ninguna versión de este contenido.",
            ["notFound"] = "Página no encontrada",
            ["notFoundText"] = "Este código o esta dirección no lleva a ninguna página. Puede que la página se haya eliminado.",
        },
        ["it"] = new()
        {
            ["choose"] = "Scegli una versione",
            ["audio"] = "Ascolta",
            ["audioHint"] = "Versione audio con il testo completo",
            ["sign"] = "Lingua dei segni",
            ["signHint"] = "Video in lingua dei segni con il suo testo scritto",
            ["signHintNamed"] = "Video in lingua dei segni ({0}) con il suo testo scritto",
            ["easyRead"] = "Facile da leggere",
            ["easyReadHint"] = "Frasi brevi e parole di tutti i giorni",
            ["fullText"] = "Testo completo",
            ["fullTextHint"] = "Tutto il testo sullo schermo",
            ["largePrint"] = "Caratteri grandi",
            ["largePrintHint"] = "Il testo a caratteri grandi",
            ["back"] = "Tutte le versioni di questo contenuto",
            ["transcript"] = "Testo scritto del video",
            ["interpreter"] = "Interprete: {0}",
            ["noVideo"] = "Il tuo browser non può riprodurre questo video. Il testo scritto è qui sotto.",
            ["empty"] = "Al momento non è disponibile nessuna versione di questo contenuto.",
            ["notFound"] = "Pagina non trovata",
            ["notFoundText"] = "Questo codice o questo indirizzo non porta a nessuna pagina. La pagina potrebbe essere stata rimossa.",
        },
        ["nl"] = new()
        {
            ["choose"] = "Kies een versie",
            ["audio"] = "Luisteren",
            ["audioHint"] = "Audioversie met de hele tekst",
            ["sign"] = "Gebarentaal",
            ["signHint"] = "Video in gebarentaal met de geschreven tekst",
            ["signHintNamed"] = "Video in gebarentaal ({0}) met de geschreven tekst",
            ["easyRead"] = "Makkelijk lezen",
            ["easyReadHint"] = "Korte zinnen en gewone woorden",
            ["fullText"] = "Volledige tekst",
            ["fullTextHint"] = "De hele tekst op het scherm",
            ["largePrint"] = "Grote letters",
            ["largePrintHint"] = "De tekst in grote letters",
            ["back"] = "Alle versies van deze inhoud",
            ["transcript"] = "Geschreven tekst van de video",
            ["interpreter"] = "Tolk: {0}",
            ["noVideo"] = "Uw browser kan deze video niet afspelen. De geschreven tekst staat hieronder.",
            ["empty"] = "Er is op dit moment geen versie van deze inhoud.",
            ["notFound"] = "Pagina niet gevonden",
            ["notFoundText"] = "Deze code of dit adres leidt niet naar een pagina. De pagina is misschien verwijderd.",
        },
        ["pt"] = new()
        {
            ["choose"] = "Escolha uma versão",
            ["audio"] = "Ouvir",
            ["audioHint"] = "Versão áudio com o texto completo",
            ["sign"] = "Língua gestual",
            ["signHint"] = "Vídeo em língua gestual com o texto escrito",
            ["signHintNamed"] = "Vídeo em língua gestual ({0}) com o texto escrito",
            ["easyRead"] = "Leitura fácil",
            ["easyReadHint"] = "Frases curtas e palavras do dia a dia",
            ["fullText"] = "Texto completo",
            ["fullTextHint"] = "Todo o texto no ecrã",
            ["largePrint"] = "Letra grande",
            ["largePrintHint"] = "O texto em letra grande",
            ["back"] = "Todas as versões deste conteúdo",
            ["transcript"] = "Texto escrito do vídeo",
            ["interpreter"] = "Intérprete: {0}",
            ["noVideo"] = "O seu navegador não consegue reproduzir este vídeo. O texto escrito está abaixo.",
            ["empty"] = "De momento, não há nenhuma versão deste conteúdo.",
            ["notFound"] = "Página não encontrada",
            ["notFoundText"] = "Este código ou endereço não leva a nenhuma página. A página pode ter sido removida.",
        },
        ["pl"] = new()
        {
            ["choose"] = "Wybierz wersję",
            ["audio"] = "Posłuchaj",
            ["audioHint"] = "Wersja audio z całym tekstem",
            ["sign"] = "Język migowy",
            ["signHint"] = "Film w języku migowym z tekstem pisanym",
            ["signHintNamed"] = "Film w języku migowym ({0}) z tekstem pisanym",
            ["easyRead"] = "Tekst łatwy do czytania",
            ["easyReadHint"] = "Krótkie zdania i proste słowa",
            ["fullText"] = "Pełny tekst",
            ["fullTextHint"] = "Cały tekst na ekranie",
            ["largePrint"] = "Duży druk",
            ["largePrintHint"] = "Tekst dużymi literami",
            ["back"] = "Wszystkie wersje tej treści",
            ["transcript"] = "Tekst pisany filmu",
            ["interpreter"] = "Tłumacz: {0}",
            ["noVideo"] = "Twoja przeglądarka nie może odtworzyć tego filmu. Tekst pisany znajduje się poniżej.",
            ["empty"] = "Obecnie nie ma żadnej wersji tej treści.",
            ["notFound"] = "Nie znaleziono strony",
            ["notFoundText"] = "Ten kod lub adres nie prowadzi do żadnej strony. Strona mogła zostać usunięta.",
        },
    };
}
