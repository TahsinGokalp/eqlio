using System.Text;
using Microsoft.Net.Http.Headers;

namespace Eqlio.Api.Sharing;

/// <summary>
/// The small pages a shared link shows besides the report itself: the password form, and the answers for a link that
/// does not work and for too many attempts. Self-contained like the reports: inline styles, no script, no image.
/// </summary>
public static class SharedReportPages
{
    public static readonly IReadOnlyList<string> Languages = Eqlio.Core.Localization.InterfaceLanguages.All;

    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["en"] = new()
        {
            ["passwordTitle"] = "Shared accessibility report",
            ["passwordIntro"] = "This report is protected by a password. Enter the password you were given to open it.",
            ["password"] = "Password",
            ["open"] = "Open the report",
            ["wrongPassword"] = "The password is not correct.",
            ["notFoundTitle"] = "Link not available",
            ["notFound"] = "This link does not exist, has expired or was revoked. Ask the person who sent it for a new one.",
            ["tooManyTitle"] = "Too many attempts",
            ["tooMany"] = "Too many attempts were made. Try again in a few minutes.",
        },
        ["tr"] = new()
        {
            ["passwordTitle"] = "Paylaşılan erişilebilirlik raporu",
            ["passwordIntro"] = "Bu rapor parolayla korunuyor. Açmak için size verilen parolayı girin.",
            ["password"] = "Parola",
            ["open"] = "Raporu aç",
            ["wrongPassword"] = "Parola doğru değil.",
            ["notFoundTitle"] = "Bağlantı kullanılamıyor",
            ["notFound"] = "Bu bağlantı yok, süresi dolmuş ya da iptal edilmiş. Gönderen kişiden yeni bir bağlantı isteyin.",
            ["tooManyTitle"] = "Çok fazla deneme",
            ["tooMany"] = "Çok fazla deneme yapıldı. Birkaç dakika sonra yeniden deneyin.",
        },
        ["de"] = new()
        {
            ["passwordTitle"] = "Geteilter Barrierefreiheitsbericht",
            ["passwordIntro"] = "Dieser Bericht ist durch ein Passwort geschützt. Geben Sie das Passwort ein, das Sie erhalten haben, um ihn zu öffnen.",
            ["password"] = "Passwort",
            ["open"] = "Bericht öffnen",
            ["wrongPassword"] = "Das Passwort ist nicht richtig.",
            ["notFoundTitle"] = "Link nicht verfügbar",
            ["notFound"] = "Dieser Link existiert nicht, ist abgelaufen oder wurde widerrufen. Bitten Sie die Person, die ihn geschickt hat, um einen neuen.",
            ["tooManyTitle"] = "Zu viele Versuche",
            ["tooMany"] = "Es wurden zu viele Versuche unternommen. Versuchen Sie es in einigen Minuten erneut.",
        },
        ["fr"] = new()
        {
            ["passwordTitle"] = "Rapport d'accessibilité partagé",
            ["passwordIntro"] = "Ce rapport est protégé par un mot de passe. Saisissez le mot de passe qui vous a été communiqué pour l'ouvrir.",
            ["password"] = "Mot de passe",
            ["open"] = "Ouvrir le rapport",
            ["wrongPassword"] = "Le mot de passe est incorrect.",
            ["notFoundTitle"] = "Lien indisponible",
            ["notFound"] = "Ce lien n'existe pas, a expiré ou a été révoqué. Demandez-en un nouveau à la personne qui vous l'a envoyé.",
            ["tooManyTitle"] = "Trop de tentatives",
            ["tooMany"] = "Trop de tentatives ont été faites. Réessayez dans quelques minutes.",
        },
        ["es"] = new()
        {
            ["passwordTitle"] = "Informe de accesibilidad compartido",
            ["passwordIntro"] = "Este informe está protegido con una contraseña. Introduzca la contraseña que le dieron para abrirlo.",
            ["password"] = "Contraseña",
            ["open"] = "Abrir el informe",
            ["wrongPassword"] = "La contraseña no es correcta.",
            ["notFoundTitle"] = "Enlace no disponible",
            ["notFound"] = "Este enlace no existe, ha caducado o se ha revocado. Pida uno nuevo a la persona que se lo envió.",
            ["tooManyTitle"] = "Demasiados intentos",
            ["tooMany"] = "Se han hecho demasiados intentos. Vuelva a intentarlo en unos minutos.",
        },
        ["pl"] = new()
        {
            ["passwordTitle"] = "Udostępniony raport dostępności",
            ["passwordIntro"] = "Ten raport jest chroniony hasłem. Aby go otworzyć, wpisz otrzymane hasło.",
            ["password"] = "Hasło",
            ["open"] = "Otwórz raport",
            ["wrongPassword"] = "Hasło jest nieprawidłowe.",
            ["notFoundTitle"] = "Łącze niedostępne",
            ["notFound"] = "To łącze nie istnieje, wygasło lub zostało unieważnione. Poproś osobę, która je wysłała, o nowe.",
            ["tooManyTitle"] = "Zbyt wiele prób",
            ["tooMany"] = "Wykonano zbyt wiele prób. Spróbuj ponownie za kilka minut.",
        },
        ["it"] = new()
        {
            ["passwordTitle"] = "Report di accessibilità condiviso",
            ["passwordIntro"] = "Questo report è protetto da una password. Inserisci la password che ti è stata data per aprirlo.",
            ["password"] = "Password",
            ["open"] = "Apri il report",
            ["wrongPassword"] = "La password non è corretta.",
            ["notFoundTitle"] = "Link non disponibile",
            ["notFound"] = "Questo link non esiste, è scaduto o è stato revocato. Chiedine uno nuovo alla persona che te lo ha inviato.",
            ["tooManyTitle"] = "Troppi tentativi",
            ["tooMany"] = "Sono stati fatti troppi tentativi. Riprova tra qualche minuto.",
        },
        ["nl"] = new()
        {
            ["passwordTitle"] = "Gedeeld toegankelijkheidsrapport",
            ["passwordIntro"] = "Dit rapport is beveiligd met een wachtwoord. Voer het wachtwoord in dat je hebt gekregen om het te openen.",
            ["password"] = "Wachtwoord",
            ["open"] = "Rapport openen",
            ["wrongPassword"] = "Het wachtwoord is niet juist.",
            ["notFoundTitle"] = "Link niet beschikbaar",
            ["notFound"] = "Deze link bestaat niet, is verlopen of is ingetrokken. Vraag een nieuwe aan de persoon die hem je heeft gestuurd.",
            ["tooManyTitle"] = "Te veel pogingen",
            ["tooMany"] = "Er zijn te veel pogingen gedaan. Probeer het over een paar minuten opnieuw.",
        },
        ["pt"] = new()
        {
            ["passwordTitle"] = "Relatório de acessibilidade partilhado",
            ["passwordIntro"] = "Este relatório está protegido por uma palavra-passe. Introduza a palavra-passe que lhe foi dada para o abrir.",
            ["password"] = "Palavra-passe",
            ["open"] = "Abrir o relatório",
            ["wrongPassword"] = "A palavra-passe não está correta.",
            ["notFoundTitle"] = "Ligação indisponível",
            ["notFound"] = "Esta ligação não existe, expirou ou foi revogada. Peça uma nova à pessoa que a enviou.",
            ["tooManyTitle"] = "Demasiadas tentativas",
            ["tooMany"] = "Foram feitas demasiadas tentativas. Tente novamente dentro de alguns minutos.",
        },
    };

    // Colours with at least 4.5:1 for text and 3:1 for the field's border and the focus ring, light and dark.
    private const string Style =
        "html{color-scheme:light dark}" +
        "body{margin:0;font:1rem/1.5 system-ui,sans-serif;color:#1c1d21;background:#fff}" +
        "main{max-width:32rem;margin:0 auto;padding:3rem 1rem}" +
        "h1{font-size:1.5rem;line-height:1.25;margin:0 0 1rem;hyphens:auto;overflow-wrap:anywhere}" +
        "label{display:block;font-weight:600;margin:1.5rem 0 .25rem}" +
        "input{box-sizing:border-box;width:100%;font:inherit;padding:.5rem .75rem;border:1px solid #6b6f7b;border-radius:.375rem;color:inherit;background:inherit}" +
        "input[aria-invalid=true]{border-color:#b42318}" +
        "button{margin-top:1rem;font:inherit;font-weight:600;padding:.5rem 1rem;min-height:2.75rem;border:0;border-radius:.375rem;color:#fff;background:#3b3fd8;cursor:pointer}" +
        "input:focus-visible,button:focus-visible{outline:3px solid #3b3fd8;outline-offset:2px}" +
        ".error{color:#b42318;font-weight:600;margin:.5rem 0 0}" +
        "@media (prefers-color-scheme:dark){body{color:#ecedf2;background:#16171b}input{border-color:#9a9eab}" +
        "input[aria-invalid=true]{border-color:#ff8a80}.error{color:#ff8a80}button{background:#8b8ef0;color:#16171b}" +
        "input:focus-visible,button:focus-visible{outline-color:#8b8ef0}}";

    /// <summary>The policy of these pages: inline styles, and a form that may only post back here.</summary>
    public const string ContentSecurityPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

    public static string Text(string language, string key) => Texts[Supported(language)][key];

    /// <summary>The form asking for a shared link's password, in the report's language.</summary>
    public static string Password(string language, bool wrongPassword)
    {
        language = Supported(language);
        var body = new StringBuilder();
        body.Append("<p id=\"intro\">").Append(Encode(Text(language, "passwordIntro"))).Append("</p>\n");
        body.Append("<form method=\"post\" action=\"\">\n");
        body.Append("<label for=\"password\">").Append(Encode(Text(language, "password"))).Append("</label>\n");
        body.Append("<input id=\"password\" name=\"password\" type=\"password\" required autocomplete=\"current-password\" ");
        body.Append(wrongPassword
            ? "aria-invalid=\"true\" aria-describedby=\"intro error\" autofocus>\n<p id=\"error\" class=\"error\">" +
              Encode(Text(language, "wrongPassword")) + "</p>\n"
            : "aria-describedby=\"intro\">\n");
        body.Append("<button type=\"submit\">").Append(Encode(Text(language, "open"))).Append("</button>\n</form>\n");
        return Page(language, Text(language, "passwordTitle"), body.ToString(), wrongPassword);
    }

    /// <summary>The answer for a link that does not exist, has expired or was revoked.</summary>
    public static string NotFound(string language) =>
        Page(language, Text(language, "notFoundTitle"), "<p>" + Encode(Text(language, "notFound")) + "</p>\n", error: false);

    /// <summary>The answer once a client address or a link has been blocked for too many attempts.</summary>
    public static string TooMany(string language) =>
        Page(language, Text(language, "tooManyTitle"), "<p>" + Encode(Text(language, "tooMany")) + "</p>\n", error: false);

    /// <summary>The first interface language the browser asks for, English otherwise.</summary>
    public static string FromAcceptLanguage(HttpRequest request)
    {
        if (StringWithQualityHeaderValue.TryParseList(request.Headers.AcceptLanguage, out var values))
        {
            foreach (var value in values.OrderByDescending(v => v.Quality ?? 1))
            {
                var code = value.Value.ToString().Split('-')[0].ToLowerInvariant();
                if (Languages.Contains(code))
                {
                    return code;
                }
            }
        }

        return "en";
    }

    private static string Supported(string language) => Languages.Contains(language) ? language : "en";

    private static string Page(string language, string title, string body, bool error)
    {
        language = Supported(language);
        // The title says first that something went wrong, as the page is new after every post.
        var documentTitle = error ? $"{Text(language, "wrongPassword")} – {title}" : title;
        return $"""
            <!DOCTYPE html>
            <html lang="{language}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="robots" content="noindex, nofollow, noarchive">
            <meta name="referrer" content="no-referrer">
            <title>{Encode(documentTitle)}</title>
            <style>{Style}</style>
            </head>
            <body>
            <main>
            <h1>{Encode(title)}</h1>
            {body}</main>
            </body>
            </html>
            """;
    }

    // Only the markup characters: letters such as ç and ğ stay as written.
    private static string Encode(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
