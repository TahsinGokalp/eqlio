using System.Globalization;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Statements;

namespace Eqlio.Core.Reports;

/// <summary>
/// Writes an accessibility statement as one self-contained HTML page, to be put on the site, in the layout of its
/// template (see <c>docs/statements.md</c>, where every section is traced to its source):
/// <list type="bullet">
/// <item>the EU model statement of Commission Implementing Decision (EU) 2018/1523, in English and German following
/// the official texts, and in Eqlio's Turkish translation;</item>
/// <item>Germany: the model with what § 12b BGG and § 7 BITV 2.0 add, or the information annex 3 of the BFSG asks of a
/// service provider;</item>
/// <item>the United Kingdom government's sample statement, keeping the wording it marks as legally required;</item>
/// <item>France: the déclaration d'accessibilité in the format the RGAA makes mandatory, with the audit's rates.</item>
/// </list>
/// Everything a person entered is written as text. The page says that the organisation is responsible for it.
/// </summary>
public static class StatementHtml
{
    /// <param name="brand">The organisation's name, logo and colour; none when not given.</param>
    public static RenderedReport Render(StatementView view, ReportBrand? brand = null)
    {
        brand ??= ReportBrand.None;
        var writer = new ReportHtml.Writer();
        var title = view.Template switch
        {
            StatementTemplate.UnitedKingdom => $"Accessibility statement for {view.Content.SiteName}",
            StatementTemplate.Germany when view.Content.Basis == GermanBasis.Bfsg => "Informationen zur Barrierefreiheit",
            StatementTemplate.Germany => "Erklärung zur Barrierefreiheit",
            StatementTemplate.France => "Déclaration d'accessibilité",
            _ => Eu.For(view.Language).Title,
        };

        writer.Raw($"<!DOCTYPE html>\n<html lang=\"{view.Language}\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"").Raw(ReportBrand.ContentSecurityPolicy).Raw("\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(title).Raw("</title>\n<style>").Raw(Style).Raw(brand.Style()).Raw(".brand { max-width: 48rem; }\n@media print { .brand { max-width: none; } }\n</style>\n</head>\n<body>\n");
        brand.WriteHeader(writer);
        writer.Raw("<main>\n");
        writer.Raw("<h1>").Text(title).Raw("</h1>\n");

        switch (view.Template)
        {
            case StatementTemplate.UnitedKingdom:
                UnitedKingdom(writer, view);
                break;
            case StatementTemplate.Germany when view.Content.Basis == GermanBasis.Bfsg:
                Bfsg(writer, view);
                break;
            case StatementTemplate.France:
                France(writer, view);
                break;
            default:
                European(writer, view);
                break;
        }

        writer.Raw("</main>\n<footer>\n<p>").Text(Responsibility(view)).Raw("</p>\n</footer>\n</body>\n</html>\n");
        return new RenderedReport(writer.ToString(), title, writer.Links);
    }

    /// <summary>The note that the organisation, not Eqlio, answers for the statement.</summary>
    public static string Responsibility(StatementView view)
    {
        var organisation = view.Content.Organisation ?? string.Empty;
        return view.Language switch
        {
            "de" when view.Content.Basis == GermanBasis.Bfsg => $"Für den Inhalt dieser Informationen und ihre Richtigkeit ist {organisation} verantwortlich.",
            "de" => $"Für den Inhalt dieser Erklärung und ihre Richtigkeit ist {organisation} verantwortlich.",
            "tr" => $"Bu beyanın içeriğinden ve doğruluğundan {organisation} sorumludur.",
            "es" => $"{organisation} es responsable de esta declaración y de la exactitud de su contenido.",
            "it" => $"{organisation} è responsabile di questa dichiarazione e dell'esattezza del suo contenuto.",
            "pl" => $"Za treść tego oświadczenia i jej prawidłowość odpowiada {organisation}.",
            "pt" => $"{organisation} é responsável por esta declaração e pela exatidão do seu conteúdo.",
            "nl" => $"{organisation} is verantwoordelijk voor deze verklaring en de juistheid van de inhoud.",
            "fr" => $"{organisation} est responsable de cette déclaration et de l'exactitude de son contenu.",
            _ => $"{organisation} is responsible for this statement and the accuracy of what it says.",
        };
    }

    /// <summary>The wording of the EU model in one language.</summary>
    private sealed record Eu(
        string Language,
        CultureInfo Culture,
        string Title,
        string Website,
        string App,
        string Pages,
        string Screens,
        Func<string, string, string, string> Commitment,
        Func<string, string> AppliesTo,
        string StatusHeading,
        Func<string, string, string> Full,
        Func<string, string, string, string> Partial,
        Func<string, string, string, string> NotCompliant,
        (string NonCompliances, string Exemptions, string Both) Reasons,
        (string NonCompliances, string Exemptions, string Both) ReasonsListed,
        string NonAccessibleHeading,
        string NonAccessibleIntro,
        Func<string, string> NonComplianceHeading,
        string BurdenHeading,
        string OutOfScopeHeading,
        string AlternativesHeading,
        Func<string, string> Criterion,
        string PreparationHeading,
        Func<string, string> PreparedOn,
        Func<string, string> SelfAssessment,
        string ThirdParty,
        Func<string, string, int, string, string, string> Evaluated,
        Func<string, string> ReviewedOn,
        string ReportLink,
        string FeedbackHeading,
        string FeedbackIntro,
        string FeedbackLink,
        string Email,
        string Phone,
        string EnforcementHeading,
        string EnforcementIntro,
        string ImprovementsHeading)
    {
        public static Eu For(string language) => language switch
        {
            "de" => German,
            "tr" => Turkish,
            "es" => Spanish,
            "it" => Italian,
            "pl" => Polish,
            "pt" => Portuguese,
            "nl" => Dutch,
            _ => English,
        };

        public string Day(DateOnly date) => date.ToString(
            Language switch { "de" => "d. MMMM yyyy", "es" or "pt" => "d 'de' MMMM 'de' yyyy", _ => "d MMMM yyyy" },
            Culture);

        private static readonly Eu English = new(
            "en",
            CultureInfo.GetCultureInfo("en-GB"),
            "Accessibility statement",
            "website",
            "mobile application",
            "pages",
            "screens",
            (organisation, subject, legislation) => $"{organisation} is committed to making its {subject} accessible, in accordance with {legislation}.",
            scope => $"This accessibility statement applies to {scope}.",
            "Compliance status",
            (subject, standard) => $"This {subject} is fully compliant with {standard}.",
            (subject, standard, reasons) => $"This {subject} is partially compliant with {standard}, due to {reasons} listed below.",
            (subject, standard, reasons) => $"This {subject} is not compliant with {standard}. The {reasons} are listed below.",
            ("the non-compliances", "the exemptions", "the non-compliances and the exemptions"),
            ("non-compliances", "exemptions", "non-compliances and the exemptions"),
            "Non-accessible content",
            "The content listed below is non-accessible for the following reasons:",
            legislation => $"Non-compliance with {legislation}",
            "Disproportionate burden",
            "The content is not within the scope of the applicable legislation",
            "Accessible alternatives",
            number => $"success criterion {number}",
            "Preparation of this accessibility statement",
            date => $"This statement was prepared on {date}.",
            organisation => $"The statement is based on a self-assessment carried out by {organisation}.",
            "The statement is based on an assessment carried out by a third party.",
            (subject, standard, count, pages, date) => $"The {subject} was evaluated against {standard} on a sample of {count} {pages}; the evaluation is dated {date}.",
            date => $"The statement was last reviewed on {date}.",
            "Read the evaluation report",
            "Feedback and contact information",
            "Tell us about content that is not accessible, or ask for information and content excluded from the scope of the legislation:",
            "Report an accessibility problem",
            "E-mail",
            "Phone",
            "Enforcement procedure",
            "If the response to your notification or request is not satisfactory, you can turn to the enforcement body:",
            "Improving accessibility");

        private static readonly Eu German = new(
            "de",
            CultureInfo.GetCultureInfo("de-DE"),
            "Erklärung zur Barrierefreiheit",
            "Website",
            "mobile Anwendung",
            "Seiten",
            "Ansichten",
            (organisation, subject, legislation) => $"{organisation} ist bemüht, die {subject} im Einklang mit {legislation} barrierefrei zugänglich zu machen.",
            scope => $"Diese Erklärung zur Barrierefreiheit gilt für {scope}.",
            "Stand der Vereinbarkeit mit den Anforderungen",
            (subject, standard) => $"Diese {subject} ist mit {standard} vollständig vereinbar.",
            (subject, standard, reasons) => $"Diese {subject} ist wegen der folgenden {reasons} teilweise mit {standard} vereinbar.",
            (subject, standard, reasons) => $"Diese {subject} ist nicht mit {standard} vereinbar. Die {reasons} sind nachstehend aufgeführt.",
            ("Unvereinbarkeiten", "Ausnahmen", "Unvereinbarkeiten und Ausnahmen"),
            ("Unvereinbarkeiten", "Ausnahmen", "Unvereinbarkeiten und Ausnahmen"),
            "Nicht barrierefreie Inhalte",
            "Die nachstehend aufgeführten Inhalte sind aus folgenden Gründen nicht barrierefrei:",
            legislation => $"Unvereinbarkeit mit {legislation}",
            "Unverhältnismäßige Belastung",
            "Die Inhalte fallen nicht in den Anwendungsbereich der anwendbaren Rechtsvorschriften",
            "Barrierefreie Alternativen",
            number => $"Erfolgskriterium {number}",
            "Erstellung dieser Erklärung zur Barrierefreiheit",
            date => $"Diese Erklärung wurde am {date} erstellt.",
            organisation => $"Die Bewertung wurde durch {organisation} selbst vorgenommen.",
            "Die Bewertung wurde durch einen Dritten vorgenommen.",
            (subject, standard, count, pages, date) => $"Die {subject} wurde an einer Stichprobe von {count} {pages} nach {standard} bewertet; die Bewertung ist vom {date}.",
            date => $"Die Erklärung wurde zuletzt am {date} überprüft.",
            "Bewertungsbericht",
            "Feedback und Kontaktangaben",
            "Teilen Sie uns Mängel in Bezug auf die Barrierefreiheit mit, oder fragen Sie Informationen über von der Anwendung der Rechtsvorschriften ausgenommene Inhalte an:",
            "Barriere melden",
            "E-Mail",
            "Telefon",
            "Durchsetzungsverfahren",
            "Wenn die Antwort auf Ihre Mitteilung oder Anfrage nicht zufriedenstellend ist, können Sie sich an die zuständige Durchsetzungsstelle wenden:",
            "Maßnahmen zur Verbesserung der Barrierefreiheit");

        // There is no official Turkish text of the model (Türkiye is not an EU member); this is Eqlio's translation.
        private static readonly Eu Turkish = new(
            "tr",
            CultureInfo.GetCultureInfo("tr-TR"),
            "Erişilebilirlik beyanı",
            "web sitesi",
            "mobil uygulama",
            "sayfa",
            "ekran",
            (organisation, subject, legislation) => $"{organisation}, {legislation} uyarınca bu {subject} için erişilebilirliği sağlamayı taahhüt eder.",
            scope => $"Bu erişilebilirlik beyanı şunlar için geçerlidir: {scope}.",
            "Uyum durumu",
            (subject, standard) => $"Bu {subject}, {standard} ile tam uyumludur.",
            (subject, standard, reasons) => $"Bu {subject}, aşağıda sıralanan {reasons} nedeniyle {standard} ile kısmen uyumludur.",
            (subject, standard, reasons) => $"Bu {subject}, {standard} ile uyumlu değildir. {reasons} aşağıda sıralanmıştır.",
            ("uyumsuzluklar", "istisnalar", "uyumsuzluklar ve istisnalar"),
            ("Uyumsuzluklar", "İstisnalar", "Uyumsuzluklar ve istisnalar"),
            "Erişilebilir olmayan içerik",
            "Aşağıda sıralanan içerik şu nedenlerle erişilebilir değildir:",
            _ => "Mevzuata uyumsuzluk",
            "Orantısız yük",
            "İçerik, uygulanacak mevzuatın kapsamı dışındadır",
            "Erişilebilir alternatifler",
            number => $"{number} başarı ölçütü",
            "Bu erişilebilirlik beyanının hazırlanması",
            date => $"Bu beyan {date} tarihinde hazırlanmıştır.",
            organisation => $"Beyan, {organisation} tarafından yapılan öz değerlendirmeye dayanır.",
            "Beyan, üçüncü bir tarafça yapılan değerlendirmeye dayanır.",
            (subject, standard, count, pages, date) => $"Bu {subject}, {count} {pages}lık bir örneklem üzerinde {standard} esas alınarak değerlendirilmiştir; değerlendirme tarihi {date}.",
            date => $"Beyan en son {date} tarihinde gözden geçirilmiştir.",
            "Değerlendirme raporu",
            "Geri bildirim ve iletişim bilgileri",
            "Erişilebilir olmayan içeriği bize bildirebilir, mevzuatın kapsamı dışında kalan bilgi ve içeriği isteyebilirsiniz:",
            "Erişilebilirlik sorunu bildirin",
            "E-posta",
            "Telefon",
            "Uygulama ve şikâyet yolu",
            "Bildiriminize ya da isteğinize verilen yanıt sizi tatmin etmezse uygulama merciine başvurabilirsiniz:",
            "Erişilebilirliği iyileştirme çalışmaları");

        // The Spanish text of Decision (EU) 2018/1523. "El"/"La" follows the subject: a website is masculine, a mobile
        // application feminine.
        private static string SpanishArticle(string subject) => subject.StartsWith("aplicación", StringComparison.Ordinal) ? "La" : "El";

        private static readonly Eu Spanish = new(
            "es",
            CultureInfo.GetCultureInfo("es-ES"),
            "Declaración de accesibilidad",
            "sitio web",
            "aplicación para dispositivos móviles",
            "páginas",
            "pantallas",
            (organisation, subject, legislation) => $"{organisation} se ha comprometido a hacer accesible su {subject}, de conformidad con {legislation}.",
            scope => $"La presente declaración de accesibilidad se aplica a {scope}.",
            "Situación de cumplimiento",
            (subject, standard) => $"{SpanishArticle(subject)} {subject} es plenamente conforme con {standard}.",
            (subject, standard, reasons) => $"{SpanishArticle(subject)} {subject} es parcialmente conforme con {standard} debido a {reasons} que se indican a continuación.",
            (subject, standard, reasons) => $"{SpanishArticle(subject)} {subject} aún no es conforme con {standard}. {reasons} se indican a continuación.",
            ("la falta de conformidad de los aspectos", "las excepciones", "la falta de conformidad de los aspectos y las excepciones"),
            ("Los aspectos no conformes", "Las excepciones", "Los aspectos no conformes y las excepciones"),
            "Contenido no accesible",
            "El contenido que se recoge a continuación no es accesible por lo siguiente:",
            legislation => $"Falta de conformidad con {legislation}",
            "Carga desproporcionada",
            "El contenido no entra dentro del ámbito de la legislación aplicable",
            "Alternativas accesibles",
            number => $"criterio de conformidad {number}",
            "Preparación de la presente declaración de accesibilidad",
            date => $"La presente declaración fue preparada el {date}.",
            organisation => $"La declaración se basa en una autoevaluación llevada a cabo por {organisation}.",
            "La declaración se basa en una evaluación llevada a cabo por un tercero.",
            (subject, standard, count, pages, date) => $"{SpanishArticle(subject)} {subject} se evaluó con respecto a {standard} sobre una muestra de {count} {pages}; la evaluación es del {date}.",
            date => $"Última revisión de la declaración: {date}.",
            "Informe de evaluación",
            "Observaciones y datos de contacto",
            "Comuníquenos el contenido que no sea accesible, o solicite información y contenido excluidos del ámbito de la legislación:",
            "Comunicar un problema de accesibilidad",
            "Correo electrónico",
            "Teléfono",
            "Procedimiento de aplicación",
            "Si la respuesta a su comunicación o solicitud no es satisfactoria, puede dirigirse al organismo encargado de la aplicación:",
            "Mejora de la accesibilidad");

        // The Italian text of Decision (EU) 2018/1523. The article, demonstrative and participle follow the subject: a
        // website is masculine, a mobile application feminine. A date takes "l'" before 8 and 11 ("l'8 marzo").
        private static bool ItalianFeminine(string subject) => subject.StartsWith("applicazione", StringComparison.Ordinal);

        private static string ItalianOn(string date) => date.StartsWith("8 ", StringComparison.Ordinal) || date.StartsWith("11 ", StringComparison.Ordinal) ? $"l'{date}" : $"il {date}";

        private static readonly Eu Italian = new(
            "it",
            CultureInfo.GetCultureInfo("it-IT"),
            "Dichiarazione di accessibilità",
            "sito web",
            "applicazione mobile",
            "pagine",
            "schermate",
            (organisation, subject, legislation) => $"{organisation} si impegna a rendere {(ItalianFeminine(subject) ? "la sua" : "il suo")} {subject} accessibile, in conformità con {legislation}.",
            scope => $"La presente dichiarazione di accessibilità si applica a {scope}.",
            "Stato di conformità",
            (subject, standard) => $"{(ItalianFeminine(subject) ? "Questa" : "Questo")} {subject} è pienamente conforme {standard}.",
            (subject, standard, reasons) => $"{(ItalianFeminine(subject) ? "Questa" : "Questo")} {subject} è parzialmente conforme {standard}, in ragione {reasons}.",
            (subject, standard, reasons) => $"{(ItalianFeminine(subject) ? "Questa" : "Questo")} {subject} non è conforme {standard}. {reasons} di seguito.",
            ("dei casi di non conformità elencati di seguito", "delle deroghe elencate di seguito", "dei casi di non conformità e delle deroghe elencati di seguito"),
            ("I casi di non conformità sono elencati", "Le deroghe sono elencate", "I casi di non conformità e le deroghe sono elencati"),
            "Contenuti non accessibili",
            "I contenuti di seguito elencati non sono accessibili per i seguenti motivi:",
            legislation => $"Mancata conformità con {legislation}",
            "Onere sproporzionato",
            "Il contenuto non rientra nell'ambito della legislazione applicabile",
            "Alternative accessibili",
            number => $"criterio di successo {number}",
            "Redazione della dichiarazione di accessibilità",
            date => $"La presente dichiarazione è stata redatta {ItalianOn(date)}.",
            organisation => $"La dichiarazione si basa su un'autovalutazione effettuata da {organisation}.",
            "La dichiarazione si basa su una valutazione effettuata da terzi.",
            (subject, standard, count, pages, date) => ItalianFeminine(subject)
                ? $"L'{subject} è stata valutata rispetto {standard} su un campione di {count} {pages}; la valutazione è stata effettuata {ItalianOn(date)}."
                : $"Il {subject} è stato valutato rispetto {standard} su un campione di {count} {pages}; la valutazione è stata effettuata {ItalianOn(date)}.",
            date => $"La dichiarazione è stata riesaminata da ultimo {ItalianOn(date)}.",
            "Relazione di valutazione",
            "Feedback e recapiti",
            "Per segnalare contenuti non accessibili, o per richiedere informazioni e contenuti esclusi dall'ambito di applicazione della legislazione:",
            "Segnala un problema di accessibilità",
            "E-mail",
            "Telefono",
            "Procedura di attuazione",
            "In caso di risposta insoddisfacente a una segnalazione o a una richiesta, è possibile rivolgersi all'organismo di attuazione:",
            "Miglioramento dell'accessibilità");

        // The Polish text of Decision (EU) 2018/1523. A website ("strona internetowa") and a mobile application
        // ("aplikacja mobilna") are both feminine; the commitment needs the genitive, and the number of pages or screens
        // its plural form (1 stronę, 2 strony, 5 stron).
        private static string PolishGenitive(string subject) => subject == "aplikacja mobilna" ? "aplikacji mobilnej" : "strony internetowej";

        private static string PolishCount(int count, string many)
        {
            var (one, few) = many == "ekranów" ? ("ekran", "ekrany") : ("stronę", "strony");
            var form = count == 1 ? one : count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? few : many;
            return $"{count} {form}";
        }

        private static readonly Eu Polish = new(
            "pl",
            CultureInfo.GetCultureInfo("pl-PL"),
            "Oświadczenie w sprawie dostępności",
            "strona internetowa",
            "aplikacja mobilna",
            "stron",
            "ekranów",
            (organisation, subject, legislation) => $"{organisation} zobowiązuje się zapewnić dostępność swojej {PolishGenitive(subject)} zgodnie z {legislation}.",
            scope => $"Niniejsze oświadczenie w sprawie dostępności ma zastosowanie do {scope}.",
            "Status pod względem zgodności",
            (subject, standard) => $"Niniejsza {subject} jest w pełni zgodna z {standard}.",
            (subject, standard, reasons) => $"Niniejsza {subject} jest częściowo zgodna z {standard}, z powodu {reasons} wymienionych poniżej.",
            (subject, standard, reasons) => $"Niniejsza {subject} jest niezgodna z {standard}. {reasons} wymieniono poniżej.",
            ("niezgodności", "wyłączeń", "niezgodności i wyłączeń"),
            ("Niezgodności", "Wyłączenia", "Niezgodności i wyłączenia"),
            "Treści niedostępne",
            "Treści wymienione poniżej są niedostępne z następujących powodów:",
            legislation => $"Niezgodność z {legislation}",
            "Nieproporcjonalne obciążenie",
            "Treść nie wchodzi w zakres mających zastosowanie przepisów",
            "Dostępne rozwiązania alternatywne",
            number => $"kryterium sukcesu {number}",
            "Przygotowanie oświadczenia w sprawie dostępności",
            date => $"Niniejsze oświadczenie sporządzono dnia {date} r.",
            organisation => $"Oświadczenie sporządzono na podstawie samooceny dokonanej przez {organisation}.",
            "Oświadczenie sporządzono na podstawie oceny przeprowadzonej przez stronę trzecią.",
            (subject, standard, count, pages, date) => $"{char.ToUpperInvariant(subject[0])}{subject[1..]} została oceniona pod względem zgodności z {standard} na próbie obejmującej {PolishCount(count, pages)}; ocenę przeprowadzono dnia {date} r.",
            date => $"Oświadczenie zostało ostatnio poddane przeglądowi w dniu {date} r.",
            "Sprawozdanie z oceny",
            "Informacje zwrotne i dane kontaktowe",
            "Prosimy zgłaszać nam treści, które nie są dostępne, oraz występować o informacje i treści wyłączone z zakresu przepisów:",
            "Zgłoś problem z dostępnością",
            "E-mail",
            "Telefon",
            "Postępowanie odwoławcze",
            "W przypadku niezadowalającej odpowiedzi na powiadomienie lub wniosek można zwrócić się do organu odpowiedzialnego za postępowanie odwoławcze:",
            "Poprawa dostępności");

        // The Portuguese text of Decision (EU) 2018/1523. Words before the subject follow its gender: a website
        // ("sítio Web") is masculine, a mobile application ("aplicação móvel") feminine.
        private static bool PortugueseFeminine(string subject) => subject.StartsWith("aplicação", StringComparison.Ordinal);

        private static string PortugueseThis(string subject) => PortugueseFeminine(subject) ? "Esta" : "Este";

        private static readonly Eu Portuguese = new(
            "pt",
            CultureInfo.GetCultureInfo("pt-PT"),
            "Declaração de acessibilidade",
            "sítio Web",
            "aplicação móvel",
            "páginas",
            "ecrãs",
            (organisation, subject, legislation) => $"{organisation} compromete-se a disponibilizar {(PortugueseFeminine(subject) ? "a sua" : "o seu")} {subject}, em conformidade com {legislation}.",
            scope => $"A presente declaração de acessibilidade aplica-se a {scope}.",
            "Estado de conformidade",
            (subject, standard) => $"{PortugueseThis(subject)} {subject} é plenamente conforme com {standard}.",
            (subject, standard, reasons) => $"{PortugueseThis(subject)} {subject} é parcialmente conforme com {standard}, em resultado {reasons} indicadas infra.",
            (subject, standard, reasons) => $"{PortugueseThis(subject)} {subject} não é conforme com {standard}. {reasons} são indicadas abaixo.",
            ("das não conformidades", "das isenções", "das não conformidades e das isenções"),
            ("As não conformidades", "As isenções", "As não conformidades e as isenções"),
            "Conteúdo não acessível",
            "O conteúdo abaixo enumerado não se encontra acessível pelas seguintes razões:",
            legislation => $"Não conformidade com {legislation}",
            "Encargo desproporcionado",
            "O conteúdo não se encontra abrangido pelo âmbito de aplicação da legislação",
            "Alternativas acessíveis",
            number => $"critério de sucesso {number}",
            "Elaboração da presente declaração de acessibilidade",
            date => $"Esta declaração foi elaborada em {date}.",
            organisation => $"A declaração baseia-se numa autoavaliação realizada por {organisation}.",
            "A declaração baseia-se numa avaliação realizada por terceiros.",
            (subject, standard, count, pages, date) => $"{PortugueseThis(subject)} {subject} foi {(PortugueseFeminine(subject) ? "avaliada" : "avaliado")} tendo como referência {standard}, numa amostra de {count} {pages}; a avaliação é de {date}.",
            date => $"A declaração foi revista em {date}.",
            "Relatório de avaliação",
            "Recolha de informações (retroação) e dados de contacto",
            "Comunique-nos os conteúdos que não sejam acessíveis, ou peça informações e conteúdos excluídos do âmbito de aplicação da legislação:",
            "Comunicar um problema de acessibilidade",
            "E-mail",
            "Telefone",
            "Procedimento de execução",
            "Se a resposta à sua notificação ou pedido não for satisfatória, pode recorrer ao organismo de execução:",
            "Melhoria da acessibilidade");

        // The Dutch text of Decision (EU) 2018/1523. The model's "[zijn]/[haar]" is written as "de", which fits any
        // organisation.
        private static readonly Eu Dutch = new(
            "nl",
            CultureInfo.GetCultureInfo("nl-NL"),
            "Toegankelijkheidsverklaring",
            "website",
            "mobiele applicatie",
            "pagina's",
            "schermen",
            (organisation, subject, legislation) => $"{organisation} streeft ernaar de {subject} toegankelijk te maken, overeenkomstig {legislation}.",
            scope => $"Deze toegankelijkheidsverklaring is van toepassing op {scope}.",
            "Nalevingsstatus",
            (subject, standard) => $"Deze {subject} voldoet volledig aan {standard}.",
            (subject, standard, reasons) => $"Deze {subject} voldoet gedeeltelijk aan {standard}, {reasons}.",
            (subject, standard, reasons) => $"Deze {subject} voldoet niet aan {standard}. {reasons} worden hieronder genoemd.",
            ("omdat niet aan de onderstaande eisen is voldaan", "omdat de volgende vrijstellingen gelden", "omdat niet aan de onderstaande eisen is voldaan en omdat de volgende vrijstellingen gelden"),
            ("De eisen waaraan niet is voldaan", "De vrijstellingen", "De eisen waaraan niet is voldaan en de vrijstellingen"),
            "Niet-toegankelijke inhoud",
            "De onderstaande inhoud is niet-toegankelijk om de volgende redenen:",
            legislation => $"Niet-naleving van {legislation}",
            "Onevenredige last",
            "De inhoud valt buiten de werkingssfeer van de toepasselijke wetgeving",
            "Toegankelijke alternatieven",
            number => $"succescriterium {number}",
            "Opstelling van deze toegankelijkheidsverklaring",
            date => $"Deze toegankelijkheidsverklaring is opgesteld op {date}.",
            organisation => $"De verklaring is gebaseerd op een zelfbeoordeling door {organisation}.",
            "De verklaring is gebaseerd op een beoordeling door een derde partij.",
            (subject, standard, count, pages, date) => $"De {subject} is beoordeeld aan de hand van {standard} op een steekproef van {count} {pages}; de beoordeling is van {date}.",
            date => $"De toegankelijkheidsverklaring is voor het laatst herzien op {date}.",
            "Evaluatieverslag",
            "Feedback en contactgegevens",
            "Meld ons inhoud die niet toegankelijk is, of vraag informatie en inhoud op die buiten de werkingssfeer van de wetgeving valt:",
            "Een toegankelijkheidsprobleem melden",
            "E-mail",
            "Telefoon",
            "Handhavingsprocedure",
            "Als het antwoord op je melding of verzoek niet bevredigend is, kun je je wenden tot de handhavingsinstantie:",
            "Toegankelijkheid verbeteren");
    }

    /// <summary>The EU model, and the German statement of § 12b BGG and § 7 BITV 2.0, which builds on it.</summary>
    private static void European(ReportHtml.Writer writer, StatementView view)
    {
        var c = view.Content;
        var eu = Eu.For(view.Language);
        var germany = view.Template == StatementTemplate.Germany;
        var mobile = view.Audit.Platform == AuditPlatform.Mobile;
        var subject = mobile ? eu.App : eu.Website;

        Paragraph(writer, eu.Commitment(c.Organisation ?? string.Empty, subject, c.Legislation ?? string.Empty));
        Paragraph(writer, eu.AppliesTo(c.Scope ?? string.Empty));

        writer.Raw("<h2>").Text(eu.StatusHeading).Raw("</h2>\n");
        var reasons = Reasons(c);
        Paragraph(writer, c.Status switch
        {
            ComplianceStatus.Full => eu.Full(subject, c.Standard ?? string.Empty),
            ComplianceStatus.Partial => eu.Partial(subject, c.Standard ?? string.Empty, Pick(eu.Reasons, reasons)),
            _ => eu.NotCompliant(subject, c.Standard ?? string.Empty, Pick(eu.ReasonsListed, reasons)),
        });

        if (reasons != Listed.None || !string.IsNullOrWhiteSpace(c.Alternatives))
        {
            writer.Raw("<h2>").Text(eu.NonAccessibleHeading).Raw("</h2>\n");
            Paragraph(writer, eu.NonAccessibleIntro);
            if (c.NonCompliances.Count > 0)
            {
                writer.Raw("<h3>").Text(eu.NonComplianceHeading(c.Legislation ?? string.Empty)).Raw("</h3>\n<ul>\n");
                foreach (var item in c.NonCompliances)
                {
                    writer.Raw("<li>").Text(item.Text);
                    if (item.Criterion is not null)
                    {
                        writer.Text($" ({eu.Criterion(item.Criterion)})");
                    }

                    writer.Raw("</li>\n");
                }

                writer.Raw("</ul>\n");
            }

            Section(writer, 3, eu.BurdenHeading, c.DisproportionateBurden);
            Section(writer, 3, eu.OutOfScopeHeading, c.OutOfScope);
            Section(writer, 3, eu.AlternativesHeading, c.Alternatives);
        }

        writer.Raw("<h2>").Text(eu.PreparationHeading).Raw("</h2>\n");
        Paragraph(writer, eu.PreparedOn(eu.Day(c.PreparedOn ?? view.Audit.Date)));
        Paragraph(writer, c.Method == EvaluationMethod.ThirdParty ? eu.ThirdParty : eu.SelfAssessment(c.Organisation ?? string.Empty));
        Paragraph(writer, eu.Evaluated(
            subject,
            c.Standard ?? string.Empty,
            view.Audit.SamplePages,
            mobile ? eu.Screens : eu.Pages,
            eu.Day(view.Audit.Date)));
        Paragraphs(writer, c.MethodNote);
        if (c.LastReviewedOn is { } reviewed)
        {
            Paragraph(writer, eu.ReviewedOn(eu.Day(reviewed)));
        }

        if (c.ReportUrl is not null)
        {
            writer.Raw("<p>").Link(c.ReportUrl, eu.ReportLink).Raw("</p>\n");
        }

        writer.Raw("<h2>").Text(eu.FeedbackHeading).Raw("</h2>\n");
        Paragraph(writer, germany
            ? "Über die folgende Kontaktmöglichkeit können Sie uns noch bestehende Barrieren mitteilen und Informationen zur Umsetzung der Barrierefreiheit erfragen:"
            : eu.FeedbackIntro);
        Contact(writer, c, eu.FeedbackLink, eu.Email, eu.Phone);
        if (germany)
        {
            // § 12b (4) BGG.
            Paragraph(writer, "Wir beantworten Ihre Mitteilung oder Anfrage spätestens innerhalb eines Monats.");
        }

        if (germany)
        {
            // § 12b (2) 3 BGG: a note on the conciliation procedure of § 16 BGG and a link to the Schlichtungsstelle.
            writer.Raw("<h2>").Text("Schlichtungsverfahren").Raw("</h2>\n");
            Paragraph(writer,
                "Wenn auch nach Ihrer Mitteilung oder Anfrage keine zufriedenstellende Lösung gefunden wurde, können Sie einen Antrag auf " +
                "Einleitung eines Schlichtungsverfahrens nach § 16 des Behindertengleichstellungsgesetzes stellen. Die Schlichtungsstelle " +
                "dient der außergerichtlichen Beilegung von Streitigkeiten; das Schlichtungsverfahren ist für die Beteiligten unentgeltlich.");
        }
        else
        {
            writer.Raw("<h2>").Text(eu.EnforcementHeading).Raw("</h2>\n");
            Paragraph(writer, eu.EnforcementIntro);
        }

        Body(writer, c);
        Section(writer, 2, eu.ImprovementsHeading, c.Improvements);
    }

    /// <summary>The information a service provider gives under § 14 and annex 3 of the BFSG.</summary>
    private static void Bfsg(ReportHtml.Writer writer, StatementView view)
    {
        var c = view.Content;
        var eu = Eu.For("de");
        var mobile = view.Audit.Platform == AuditPlatform.Mobile;
        var subject = mobile ? eu.App : eu.Website;

        Paragraph(writer,
            $"{c.Organisation} gibt hier nach § 14 und Anlage 3 des Barrierefreiheitsstärkungsgesetzes (BFSG) an, wie die Dienstleistung " +
            "die Barrierefreiheitsanforderungen erfüllt.");
        Paragraph(writer, $"Diese Informationen gelten für {c.Scope}.");

        Section(writer, 2, "Allgemeine Beschreibung der Dienstleistung", c.ServiceDescription);
        Section(writer, 2, "Erläuterungen zur Durchführung der Dienstleistung", c.ServiceDelivery);

        writer.Raw("<h2>").Text("Wie die Dienstleistung die Barrierefreiheitsanforderungen erfüllt").Raw("</h2>\n");
        Paragraph(writer, eu.Evaluated(subject, c.Standard ?? string.Empty, view.Audit.SamplePages, mobile ? eu.Screens : eu.Pages, eu.Day(view.Audit.Date)));
        Paragraph(writer, c.Method == EvaluationMethod.ThirdParty ? eu.ThirdParty : eu.SelfAssessment(c.Organisation ?? string.Empty));
        Paragraphs(writer, c.MethodNote);
        if (c.NonCompliances.Count > 0)
        {
            writer.Raw("<h3>").Text("Bekannte Barrieren").Raw("</h3>\n<ul>\n");
            foreach (var item in c.NonCompliances)
            {
                writer.Raw("<li>").Text(item.Text);
                if (item.Criterion is not null)
                {
                    writer.Text($" ({eu.Criterion(item.Criterion)})");
                }

                writer.Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }

        Section(writer, 3, eu.AlternativesHeading, c.Alternatives);
        if (c.ReportUrl is not null)
        {
            writer.Raw("<p>").Link(c.ReportUrl, eu.ReportLink).Raw("</p>\n");
        }

        writer.Raw("<h2>").Text("Zuständige Marktüberwachungsbehörde").Raw("</h2>\n");
        Body(writer, c);

        if (c.FeedbackUrl is not null || c.ContactEmail is not null || c.ContactPhone is not null || c.ContactDetails is not null)
        {
            writer.Raw("<h2>").Text("Kontakt").Raw("</h2>\n");
            Paragraph(writer, "Barrieren und Fragen zur Barrierefreiheit können Sie uns hier mitteilen:");
            Contact(writer, c, eu.FeedbackLink, eu.Email, eu.Phone);
        }

        Section(writer, 2, eu.ImprovementsHeading, c.Improvements);

        writer.Raw("<h2>").Text("Stand dieser Informationen").Raw("</h2>\n");
        Paragraph(writer, $"Diese Informationen wurden am {eu.Day(c.PreparedOn ?? view.Audit.Date)} erstellt.");
        if (c.LastReviewedOn is { } reviewed)
        {
            Paragraph(writer, $"Sie wurden zuletzt am {eu.Day(reviewed)} überprüft.");
        }
    }

    /// <summary>The United Kingdom's sample statement, with the wording it marks as legally required unchanged.</summary>
    private static void UnitedKingdom(ReportHtml.Writer writer, StatementView view)
    {
        const string Regulations = "the Public Sector Bodies (Websites and Mobile Applications) (No. 2) Accessibility Regulations 2018";
        var c = view.Content;
        var culture = CultureInfo.GetCultureInfo("en-GB");
        string Day(DateOnly date) => date.ToString("d MMMM yyyy", culture);
        var subject = view.Audit.Platform == AuditPlatform.Mobile ? "mobile application" : "website";
        var standard = $"Web Content Accessibility Guidelines version {view.Audit.WcagVersion} {view.Audit.WcagLevel} standard";
        var shortStandard = $"WCAG {view.Audit.WcagVersion} {view.Audit.WcagLevel} standard";

        Paragraph(writer, $"This accessibility statement applies to {c.Scope}.");
        Paragraph(writer, $"This {subject} is run by {c.Organisation}.");

        writer.Raw("<h2>").Text("Feedback and contact information").Raw("</h2>\n");
        Paragraph(writer, "If you find any problems not listed on this page or think we’re not meeting accessibility requirements, contact:");
        Contact(writer, c, "Report an accessibility problem", "Email", "Call");
        Paragraphs(writer, c.Alternatives);

        writer.Raw("<h2>").Text("Enforcement procedure").Raw("</h2>\n<p>");
        if (c.NorthernIreland)
        {
            writer.Text("If you’re not happy with how we respond to your complaint, contact the ")
                .Link("https://www.equalityni.org/Home", "Equality Commission for Northern Ireland (ECNI)").Raw(".");
        }
        else
        {
            writer.Text($"The Equality and Human Rights Commission (EHRC) is responsible for enforcing {Regulations} (the ‘accessibility regulations’). If you’re not happy with how we respond to your complaint, ")
                .Link("https://www.equalityadvisoryservice.com/", "contact the Equality Advisory and Support Service (EASS)").Raw(".");
        }

        writer.Raw("</p>\n");

        writer.Raw("<h2>").Text($"Technical information about this {subject}’s accessibility").Raw("</h2>\n");
        Paragraph(writer, $"{c.Organisation} is committed to making its {subject} accessible, in accordance with {Regulations}.");
        writer.Raw("<h3>").Text("Compliance status").Raw("</h3>\n");
        Paragraph(writer, $"The {subject} has been tested against the Web Content Accessibility Guidelines (WCAG) {view.Audit.WcagVersion} {view.Audit.WcagLevel} standard.");
        var link = WcagUrl(view.Audit.WcagVersion);
        var reasons = Reasons(c);
        writer.Raw("<p>");
        switch (c.Status)
        {
            case ComplianceStatus.Full:
                writer.Text($"This {subject} is fully compliant with the ").Link(link, standard).Raw(".");
                break;
            case ComplianceStatus.Partial:
                writer.Text($"This {subject} is partially compliant with the ").Link(link, standard)
                    .Text($", due to {Pick(("the non-compliances", "the exemptions", "the non-compliances and exemptions"), reasons)} listed below.");
                break;
            default:
                writer.Text($"This {subject} is not compliant with the ").Link(link, standard)
                    .Text($". The {Pick(("non-compliances", "exemptions", "non-compliances and exemptions"), reasons)} are listed below.");
                break;
        }

        writer.Raw("</p>\n");

        // Left out only when fully compliant with nothing to list; otherwise the three subheadings are legally required.
        if (c.Status != ComplianceStatus.Full || reasons != Listed.None)
        {
            writer.Raw("<h2>").Text("Non-accessible content").Raw("</h2>\n");
            Paragraph(writer, "The content listed below is non-accessible for the following reasons.");
            writer.Raw("<h3>").Text("Non-compliance with the accessibility regulations").Raw("</h3>\n");
            if (c.NonCompliances.Count == 0)
            {
                Paragraph(writer, "There are no non-compliances to list.");
            }

            foreach (var item in c.NonCompliances)
            {
                var text = item.Text.TrimEnd();
                if (!text.EndsWith('.') && !text.EndsWith('!') && !text.EndsWith('?'))
                {
                    text += ".";
                }

                Paragraph(writer, item.Criterion is null
                    ? text
                    : $"{text} This fails WCAG {view.Audit.WcagVersion} success criterion {item.Criterion}.");
            }

            writer.Raw("<h3>").Text("Disproportionate burden").Raw("</h3>\n");
            Paragraphs(writer, c.DisproportionateBurden ?? "We are not claiming a disproportionate burden.");
            writer.Raw("<h3>").Text("Content that’s not within the scope of the accessibility regulations").Raw("</h3>\n");
            Paragraphs(writer, c.OutOfScope ?? "There is no content outside the scope of the accessibility regulations to list.");
        }

        Section(writer, 2, "What we’re doing to improve accessibility", c.Improvements);

        writer.Raw("<h2>").Text("Preparation of this accessibility statement").Raw("</h2>\n");
        var prepared = $"This statement was prepared on {Day(c.PreparedOn ?? view.Audit.Date)}.";
        if (c.LastReviewedOn is { } reviewed)
        {
            prepared += $" It was last reviewed on {Day(reviewed)}.";
        }

        Paragraph(writer, prepared);
        Paragraph(writer, $"This {subject} was last tested on {Day(view.Audit.Date)} against the {shortStandard}.");
        var by = c.Method == EvaluationMethod.ThirdParty
            ? view.Audit.Auditor is { } auditor ? $"The test was carried out by {auditor}, a third party." : "The test was carried out by a third party."
            : $"The test was carried out by {c.Organisation}.";
        Paragraph(writer, $"{by} A sample of {view.Audit.SamplePages} {(view.Audit.Platform == AuditPlatform.Mobile ? "screens" : "pages")} was audited against the {shortStandard}.");
        Paragraphs(writer, c.MethodNote);
        if (c.ReportUrl is not null)
        {
            writer.Raw("<p>").Link(c.ReportUrl, "You can read the full accessibility test report").Raw(".</p>\n");
        }
    }

    /// <summary>
    /// The French statement, section by section as the RGAA's mandatory format has it: the commitment and the plans,
    /// the compliance status with the share of criteria met and the average rate, the non-accessible content in its
    /// three parts, how the statement was established (technologies, test environment, tools, pages checked), the
    /// feedback mechanism and the recourse to the Défenseur des droits, whose wording is fixed.
    /// </summary>
    private static void France(ReportHtml.Writer writer, StatementView view)
    {
        var c = view.Content;
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        string Day(DateOnly date) => date.ToString("d MMMM yyyy", culture);
        var mobile = view.Audit.Platform == AuditPlatform.Mobile;
        var service = c.SiteName ?? c.Scope ?? string.Empty;

        writer.Raw("<p>").Text($"{c.Organisation} s'engage à rendre {(mobile ? "son application mobile" : "son site internet")} accessible conformément à {c.Legislation ?? StatementRules.FrenchLegislation}.").Raw("</p>\n");
        if (c.MultiYearPlanUrl is not null || c.ActionPlanUrl is not null)
        {
            writer.Raw("<p>").Text("À cette fin, il met en œuvre la stratégie et les actions suivantes :").Raw("</p>\n<ul>\n");
            if (c.MultiYearPlanUrl is not null)
            {
                writer.Raw("<li>").Link(c.MultiYearPlanUrl, "Schéma pluriannuel de mise en accessibilité").Raw("</li>\n");
            }

            if (c.ActionPlanUrl is not null)
            {
                writer.Raw("<li>").Link(c.ActionPlanUrl, "Plan d'action de l'année en cours").Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }

        Paragraph(writer, $"Cette déclaration d'accessibilité s'applique à {c.Scope}.");

        writer.Raw("<h2>").Text("État de conformité").Raw("</h2>\n");
        var status = c.Status switch
        {
            ComplianceStatus.Full => "totalement conforme",
            ComplianceStatus.Partial => "partiellement conforme",
            _ => "non conforme",
        };
        Paragraph(writer, $"{service} est {status} avec {c.Standard}.");

        writer.Raw("<h3>").Text("Résultats des tests").Raw("</h3>\n");
        var by = c.Method == EvaluationMethod.ThirdParty
            ? view.Audit.Auditor is { } auditor ? $"par {auditor}" : "par un prestataire externe"
            : "en interne";
        writer.Raw("<p>").Text($"L'audit de conformité réalisé {by} révèle que :").Raw("</p>\n<ul>\n");
        var rates = view.Audit.Rgaa;
        writer.Raw("<li>").Text(rates?.Percentage is { } percentage
            ? $"{RgaaReportHtml.Percent(percentage)} des critères du RGAA sont respectés ;"
            : "le pourcentage de critères du RGAA respectés n'a pas pu être calculé.").Raw("</li>\n");
        if (rates?.Average is { } average)
        {
            writer.Raw("<li>").Text($"le taux moyen de conformité du service en ligne s'élève à {RgaaReportHtml.Percent(average)}.").Raw("</li>\n");
        }

        writer.Raw("</ul>\n");
        Paragraphs(writer, c.MethodNote);
        if (c.ReportUrl is not null)
        {
            writer.Raw("<p>").Link(c.ReportUrl, "Consulter le rapport d'audit").Raw("</p>\n");
        }

        writer.Raw("<h2>").Text("Contenus non accessibles").Raw("</h2>\n");
        Paragraph(writer, "Les contenus listés ci-dessous ne sont pas accessibles pour les raisons suivantes.");
        writer.Raw("<h3>").Text("Non-conformité").Raw("</h3>\n");
        if (c.NonCompliances.Count == 0)
        {
            Paragraph(writer, "Aucune non-conformité n'est à signaler.");
        }
        else
        {
            writer.Raw("<ul>\n");
            foreach (var item in c.NonCompliances)
            {
                writer.Raw("<li>").Text(item.Text).Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }

        writer.Raw("<h3>").Text("Dérogations pour charge disproportionnée").Raw("</h3>\n");
        Paragraphs(writer, c.DisproportionateBurden ?? "Aucune dérogation pour charge disproportionnée n'est invoquée.");
        writer.Raw("<h3>").Text("Contenus non soumis à l'obligation d'accessibilité").Raw("</h3>\n");
        Paragraphs(writer, c.OutOfScope ?? "Aucun contenu non soumis à l'obligation d'accessibilité n'est à signaler.");
        Section(writer, 3, "Alternatives accessibles", c.Alternatives);

        writer.Raw("<h2>").Text("Établissement de cette déclaration d'accessibilité").Raw("</h2>\n");
        var prepared = $"Cette déclaration a été établie le {Day(c.PreparedOn ?? view.Audit.Date)}.";
        if (c.LastReviewedOn is { } reviewed)
        {
            prepared += $" Elle a été mise à jour le {Day(reviewed)}.";
        }

        Paragraph(writer, prepared);
        Section(writer, 3, mobile ? "Technologies utilisées pour la réalisation de l'application mobile" : "Technologies utilisées pour la réalisation du site web", c.Technologies);
        if (c.TestEnvironment is not null)
        {
            writer.Raw("<h3>").Text("Environnement de test").Raw("</h3>\n");
            Paragraph(writer, "Agents utilisateurs, technologies d'assistance et outils utilisés pour vérifier l'accessibilité :");
            Paragraphs(writer, c.TestEnvironment);
        }

        Section(writer, 3, "Outils utilisés lors de l'évaluation", c.Tools);
        writer.Raw("<h3>").Text(mobile ? "Écrans de l'application ayant fait l'objet de la vérification de conformité" : "Pages du site ayant fait l'objet de la vérification de conformité").Raw("</h3>\n");
        if (view.Audit.PageUrls is { Count: > 0 } pages)
        {
            writer.Raw("<ul>\n");
            foreach (var page in pages)
            {
                writer.Raw("<li>").Text(page).Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }
        else
        {
            Paragraph(writer, $"L'audit a porté sur {c.Scope} dans son ensemble.");
        }

        writer.Raw("<h2>").Text("Retour d'information et contact").Raw("</h2>\n");
        Paragraph(writer, $"Si vous n'arrivez pas à accéder à un contenu ou à un service, vous pouvez contacter le responsable {(mobile ? "de l'application mobile" : "du site internet")} pour être orienté vers une alternative accessible ou obtenir le contenu sous une autre forme.");
        Contact(writer, c, "Envoyer un message", "Courriel", "Téléphone");
        Improvements(writer, c);

        writer.Raw("<h2>").Text("Voies de recours").Raw("</h2>\n");
        Paragraph(writer, "Cette procédure est à utiliser dans le cas suivant : vous avez signalé au responsable du site internet un défaut d'accessibilité qui vous empêche d'accéder à un contenu ou à un des services du portail et vous n'avez pas obtenu de réponse satisfaisante.");
        writer.Raw("<ul>\n<li>").Link(FrenchRightsContactUrl, "Écrire un message au Défenseur des droits").Raw("</li>\n");
        writer.Raw("<li>").Link(FrenchRightsDelegatesUrl, "Contacter le délégué du Défenseur des droits près de chez vous").Raw("</li>\n");
        writer.Raw("<li>").Text("Envoyer un courrier par la poste (gratuit, ne pas mettre de timbre) : Défenseur des droits, Libre réponse 71120, 75342 Paris CEDEX 07").Raw("</li>\n</ul>\n");
    }

    private static void Improvements(ReportHtml.Writer writer, StatementContent c) =>
        Section(writer, 3, "Améliorations prévues", c.Improvements);

    /// <summary>The Défenseur des droits' contact form, as the RGAA's model statement links it.</summary>
    public const string FrenchRightsContactUrl = "https://www.defenseurdesdroits.fr/nous-contacter-355";

    /// <summary>The map of the Défenseur des droits' delegates, as the RGAA's model statement links it.</summary>
    public const string FrenchRightsDelegatesUrl = "https://www.defenseurdesdroits.fr/carte-des-delegues";

    /// <summary>The enforcement body, or the Schlichtungsstelle, or the market surveillance authority: name, link, contact.</summary>
    private static void Body(ReportHtml.Writer writer, StatementContent c)
    {
        if (c.EnforcementBody is null)
        {
            return;
        }

        writer.Raw("<p>");
        if (c.EnforcementUrl is not null)
        {
            writer.Link(c.EnforcementUrl, c.EnforcementBody);
        }
        else
        {
            writer.Text(c.EnforcementBody);
        }

        writer.Raw("</p>\n");
        Paragraphs(writer, c.EnforcementContact);
    }

    /// <summary>The feedback mechanism and contact details, as a list.</summary>
    private static void Contact(ReportHtml.Writer writer, StatementContent c, string feedbackLink, string email, string phone)
    {
        if (c.FeedbackUrl is not null || c.ContactEmail is not null || c.ContactPhone is not null)
        {
            writer.Raw("<ul>\n");
            if (c.FeedbackUrl is not null)
            {
                writer.Raw("<li>").Link(c.FeedbackUrl, feedbackLink).Raw("</li>\n");
            }

            if (c.ContactEmail is not null)
            {
                writer.Raw("<li>").Text($"{email}: {c.ContactEmail}").Raw("</li>\n");
            }

            if (c.ContactPhone is not null)
            {
                writer.Raw("<li>").Text($"{phone}: {c.ContactPhone}").Raw("</li>\n");
            }

            writer.Raw("</ul>\n");
        }

        Paragraphs(writer, c.ContactDetails);
    }

    private enum Listed
    {
        None,
        NonCompliances,
        Exemptions,
        Both,
    }

    /// <summary>Whether the statement lists non-compliances, exemptions (disproportionate burden, out of scope) or both.</summary>
    private static Listed Reasons(StatementContent c)
    {
        var non = c.NonCompliances.Count > 0;
        var exempt = !string.IsNullOrWhiteSpace(c.DisproportionateBurden) || !string.IsNullOrWhiteSpace(c.OutOfScope);
        return (non, exempt) switch
        {
            (true, true) => Listed.Both,
            (true, false) => Listed.NonCompliances,
            (false, true) => Listed.Exemptions,
            _ => Listed.None,
        };
    }

    private static string Pick((string NonCompliances, string Exemptions, string Both) words, Listed listed) => listed switch
    {
        Listed.Exemptions => words.Exemptions,
        Listed.Both => words.Both,
        _ => words.NonCompliances,
    };

    private static string WcagUrl(string version) => version switch
    {
        "2.0" => "https://www.w3.org/TR/WCAG20/",
        "2.1" => "https://www.w3.org/TR/WCAG21/",
        _ => "https://www.w3.org/TR/WCAG22/",
    };

    private static void Paragraph(ReportHtml.Writer writer, string text) => writer.Raw("<p>").Text(text).Raw("</p>\n");

    /// <summary>Text a person entered: a paragraph for each block separated by a blank line, line breaks kept.</summary>
    private static void Paragraphs(ReportHtml.Writer writer, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var blocks = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var block in blocks)
        {
            writer.Raw("<p>");
            var lines = block.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    writer.Raw("<br>");
                }

                writer.Text(lines[i].Trim());
            }

            writer.Raw("</p>\n");
        }
    }

    private static void Section(ReportHtml.Writer writer, int level, string heading, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        writer.Raw($"<h{level}>").Text(heading).Raw($"</h{level}>\n");
        Paragraphs(writer, text);
    }

    /// <summary>Plain, readable styles for a page meant to be put on a site; colours meet 4.5:1 on white.</summary>
    private const string Style = """
        :root { color: #1a1a1a; font-family: "Liberation Sans", "DejaVu Sans", Arial, Helvetica, sans-serif; font-size: 100%; line-height: 1.5; }
        body { margin: 0; padding: 1.5rem 1rem; }
        main, footer { max-width: 48rem; margin: 0 auto; }
        h1 { font-size: 1.9rem; line-height: 1.2; margin: 0 0 1rem; }
        h2 { font-size: 1.4rem; margin: 2rem 0 .5rem; }
        h3 { font-size: 1.15rem; margin: 1.5rem 0 .5rem; }
        h1, h2, h3 { break-after: avoid; page-break-after: avoid; overflow-wrap: anywhere; }
        p, li { overflow-wrap: anywhere; }
        a { color: #0b4fa8; text-decoration: underline; }
        a:focus-visible { outline: 3px solid #1a1a1a; outline-offset: 2px; }
        footer { margin-top: 3rem; padding-top: .5rem; border-top: 1px solid #6b6b6b; font-size: .9rem; }
        @page { size: A4; margin: 16mm 14mm; }
        @media print { body { padding: 0; } main, footer { max-width: none; } }
        """;
}
