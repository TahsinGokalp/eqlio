using System.Collections.Frozen;
using Eqlio.Core.Rules;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits.Europe;

/// <summary>
/// A clause of EN 301 549 that an audit of web content lists. A clause of chapter 9 stands for one WCAG success
/// criterion (<see cref="Wcag"/>); the other clauses have no WCAG counterpart and are checked by hand only.
/// </summary>
/// <param name="Number">The clause number, for example <c>9.1.4.3</c> or <c>12.1.1</c>.</param>
/// <param name="Wcag">The WCAG success criterion the clause requires; null for a clause checked by hand only.</param>
/// <param name="Names">
/// For a clause without a WCAG counterpart, its short name by language (<c>en</c>, <c>tr</c>, <c>de</c>, <c>fr</c>,
/// <c>es</c>, <c>it</c>, <c>nl</c>, <c>pt</c>, <c>pl</c>); the English name is the clause title, the others are Eqlio's
/// own translations. Chapter 9 clauses take the criterion's names.
/// </param>
public sealed record En301549Clause(string Number, string? Wcag, IReadOnlyDictionary<string, string>? Names = null);

/// <summary>One version of EN 301 549, with where it comes from and the clauses an audit of web content lists.</summary>
/// <param name="Version">For example <c>3.2.1</c>.</param>
/// <param name="Published">The month the version was published, as on its title page.</param>
/// <param name="WcagVersion">The WCAG version its chapter 9 refers to; the audit's criteria follow it.</param>
/// <param name="SourceUrl">The version's document at ETSI.</param>
/// <param name="OfficialJournal">
/// The number of the Commission Implementing Decision that cites it in the Official Journal of the European Union, if
/// any; until a version is cited, it gives no
/// presumption of conformity with the directives.
/// </param>
public sealed record En301549Version(
    string Version,
    string Published,
    string WcagVersion,
    string WcagLevel,
    string SourceUrl,
    string? OfficialJournal,
    IReadOnlyList<En301549Clause> Clauses)
{
    /// <summary>The clause with this number, if the version lists it.</summary>
    public En301549Clause? Clause(string number) => Clauses.FirstOrDefault(c => c.Number == number);

    /// <summary>The clause standing for a WCAG success criterion, if the version has one.</summary>
    public En301549Clause? ClauseForCriterion(string wcag) => Clauses.FirstOrDefault(c => c.Wcag == wcag);
}

/// <summary>
/// EN 301 549, the European standard for accessible ICT, as data: the clause numbers of the versions Eqlio keeps, the
/// WCAG success criterion each clause of chapter 9 requires, and the other clauses that apply to web content and are
/// checked by hand. Only clause numbers and short names are kept; the standard's text is not reproduced
/// (see <c>docs/en-301-549.md</c>).
/// </summary>
/// <remarks>
/// Chapter 9 numbers each requirement as 9 followed by the WCAG criterion's number (9.1.4.3 is 1.4.3 Contrast
/// (Minimum)); Level AAA criteria are void there. Version 4.1.1 refers to WCAG 2.2 and leaves 9.4.1.1 (4.1.1 Parsing)
/// void. The clause lists of chapter 9 are written out below and checked by the tests against WCAG, so a mistake in
/// either fails them.
/// </remarks>
public static class En301549
{
    /// <summary>The version a new audit uses: the one cited in the Official Journal.</summary>
    public const string DefaultVersion = "3.2.1";

    /// <summary>
    /// The rule engine's tag that marks a rule as checking part of EN 301 549; <c>EN-301-549v4</c> marks a rule for a
    /// clause that only version 4 has.
    /// </summary>
    public const string EngineStandardTag = "EN-301-549";

    /// <summary>The rule engine's tag for a rule whose clause only version 4 has.</summary>
    public const string EngineVersion4Tag = "EN-301-549v4";

    /// <summary>The prefix of the rule engine's tags that name a clause, as in <c>EN-9.1.4.3</c>.</summary>
    public const string EngineClauseTagPrefix = "EN-";

    private static readonly string[] Chapter9V3 =
    [
        "9.1.1.1", "9.1.2.1", "9.1.2.2", "9.1.2.3", "9.1.2.4", "9.1.2.5", "9.1.3.1", "9.1.3.2", "9.1.3.3", "9.1.3.4",
        "9.1.3.5", "9.1.4.1", "9.1.4.2", "9.1.4.3", "9.1.4.4", "9.1.4.5", "9.1.4.10", "9.1.4.11", "9.1.4.12", "9.1.4.13",
        "9.2.1.1", "9.2.1.2", "9.2.1.4", "9.2.2.1", "9.2.2.2", "9.2.3.1", "9.2.4.1", "9.2.4.2", "9.2.4.3", "9.2.4.4",
        "9.2.4.5", "9.2.4.6", "9.2.4.7", "9.2.5.1", "9.2.5.2", "9.2.5.3", "9.2.5.4", "9.3.1.1", "9.3.1.2", "9.3.2.1",
        "9.3.2.2", "9.3.2.3", "9.3.2.4", "9.3.3.1", "9.3.3.2", "9.3.3.3", "9.3.3.4", "9.4.1.1", "9.4.1.2", "9.4.1.3",
    ];

    private static readonly string[] Chapter9V4 =
    [
        "9.1.1.1", "9.1.2.1", "9.1.2.2", "9.1.2.3", "9.1.2.4", "9.1.2.5", "9.1.3.1", "9.1.3.2", "9.1.3.3", "9.1.3.4",
        "9.1.3.5", "9.1.4.1", "9.1.4.2", "9.1.4.3", "9.1.4.4", "9.1.4.5", "9.1.4.10", "9.1.4.11", "9.1.4.12", "9.1.4.13",
        "9.2.1.1", "9.2.1.2", "9.2.1.4", "9.2.2.1", "9.2.2.2", "9.2.3.1", "9.2.4.1", "9.2.4.2", "9.2.4.3", "9.2.4.4",
        "9.2.4.5", "9.2.4.6", "9.2.4.7", "9.2.4.11", "9.2.5.1", "9.2.5.2", "9.2.5.3", "9.2.5.4", "9.2.5.7", "9.2.5.8",
        "9.3.1.1", "9.3.1.2", "9.3.2.1", "9.3.2.2", "9.3.2.3", "9.3.2.4", "9.3.2.6", "9.3.3.1", "9.3.3.2", "9.3.3.3",
        "9.3.3.4", "9.3.3.7", "9.3.3.8", "9.4.1.2", "9.4.1.3",
    ];

    public static readonly IReadOnlyList<En301549Version> All =
    [
        new(
            "3.2.1",
            "2021-03",
            "2.1",
            "AA",
            "https://www.etsi.org/deliver/etsi_en/301500_301599/301549/03.02.01_60/en_301549v030201p.pdf",
            "2021/1339",
            [
                .. Chapter9V3.Select(Web),
                M("5.2", "Activation of accessibility features", "Erişilebilirlik özelliklerini etkinleştirme", "Aktivierung von Barrierefreiheitsfunktionen", "Activation des fonctions d'accessibilité", "Activación de las funciones de accesibilidad", "Attivazione delle funzionalità di accessibilità", "Activering van toegankelijkheidsfuncties", "Ativação das funcionalidades de acessibilidade", "Aktywacja funkcji dostępności"),
                M("5.3", "Biometrics", "Biyometri", "Biometrie", "Biométrie", "Biometría", "Biometria", "Biometrie", "Biometria", "Biometria"),
                M("5.4", "Preservation of accessibility information during conversion", "Dönüştürmede erişilebilirlik bilgisinin korunması", "Erhalt von Barrierefreiheitsinformationen bei der Konvertierung", "Préservation des informations d'accessibilité lors de la conversion", "Conservación de la información de accesibilidad durante la conversión", "Conservazione delle informazioni di accessibilità durante la conversione", "Behoud van toegankelijkheidsinformatie bij conversie", "Preservação da informação de acessibilidade durante a conversão", "Zachowanie informacji o dostępności podczas konwersji"),
                M("7.1.1", "Captioning playback", "Altyazı oynatma", "Wiedergabe von Untertiteln", "Lecture des sous-titres", "Reproducción de subtítulos", "Riproduzione dei sottotitoli", "Weergave van ondertitels", "Reprodução de legendas", "Odtwarzanie napisów"),
                M("7.1.2", "Captioning synchronization", "Altyazı eşzamanlaması", "Synchronisation von Untertiteln", "Synchronisation des sous-titres", "Sincronización de subtítulos", "Sincronizzazione dei sottotitoli", "Synchronisatie van ondertitels", "Sincronização de legendas", "Synchronizacja napisów"),
                M("7.1.3", "Preservation of captioning", "Altyazının korunması", "Erhalt von Untertiteln", "Préservation des sous-titres", "Conservación de los subtítulos", "Conservazione dei sottotitoli", "Behoud van ondertitels", "Preservação das legendas", "Zachowanie napisów"),
                M("7.1.4", "Captions characteristics", "Altyazı özellikleri", "Eigenschaften von Untertiteln", "Caractéristiques des sous-titres", "Características de los subtítulos", "Caratteristiche dei sottotitoli", "Kenmerken van ondertitels", "Características das legendas", "Cechy napisów"),
                M("7.1.5", "Spoken subtitles", "Sesli altyazılar", "Gesprochene Untertitel", "Sous-titres parlés", "Subtítulos hablados", "Sottotitoli parlati", "Gesproken ondertitels", "Legendas faladas", "Napisy mówione"),
                M("7.2.1", "Audio description playback", "Sesli betimleme oynatma", "Wiedergabe von Audiodeskription", "Lecture de l'audiodescription", "Reproducción de la audiodescripción", "Riproduzione dell'audiodescrizione", "Weergave van audiodescriptie", "Reprodução da audiodescrição", "Odtwarzanie audiodeskrypcji"),
                M("7.2.2", "Audio description synchronization", "Sesli betimleme eşzamanlaması", "Synchronisation von Audiodeskription", "Synchronisation de l'audiodescription", "Sincronización de la audiodescripción", "Sincronizzazione dell'audiodescrizione", "Synchronisatie van audiodescriptie", "Sincronização da audiodescrição", "Synchronizacja audiodeskrypcji"),
                M("7.2.3", "Preservation of audio description", "Sesli betimlemenin korunması", "Erhalt von Audiodeskription", "Préservation de l'audiodescription", "Conservación de la audiodescripción", "Conservazione dell'audiodescrizione", "Behoud van audiodescriptie", "Preservação da audiodescrição", "Zachowanie audiodeskrypcji"),
                M("7.3", "User controls for captions and audio description", "Altyazı ve sesli betimleme için kullanıcı denetimleri", "Bedienelemente für Untertitel und Audiodeskription", "Commandes utilisateur pour les sous-titres et l'audiodescription", "Controles de usuario para subtítulos y audiodescripción", "Controlli utente per sottotitoli e audiodescrizione", "Gebruikersbediening voor ondertitels en audiodescriptie", "Controlos do utilizador para legendas e audiodescrição", "Elementy sterujące użytkownika dla napisów i audiodeskrypcji"),
                M("9.6", "WCAG conformance requirements", "WCAG uyum gereklilikleri", "WCAG-Konformitätsanforderungen", "Exigences de conformité aux WCAG", "Requisitos de conformidad con las WCAG", "Requisiti di conformità alle WCAG", "WCAG-conformiteitseisen", "Requisitos de conformidade com as WCAG", "Wymagania zgodności z WCAG"),
                M("10", "Non-web documents", "Web dışı belgeler", "Nicht-Web-Dokumente", "Documents non web", "Documentos no web", "Documenti non web", "Niet-webdocumenten", "Documentos não web", "Dokumenty inne niż internetowe"),
                M("11.8.2", "Accessible content creation", "Erişilebilir içerik oluşturma", "Erstellung barrierefreier Inhalte", "Création de contenu accessible", "Creación de contenido accesible", "Creazione di contenuti accessibili", "Creatie van toegankelijke content", "Criação de conteúdo acessível", "Tworzenie dostępnych treści"),
                M("11.8.3", "Preservation of accessibility information in transformations", "Dönüşümlerde erişilebilirlik bilgisinin korunması", "Erhalt von Barrierefreiheitsinformationen bei Umwandlungen", "Préservation des informations d'accessibilité lors des transformations", "Conservación de la información de accesibilidad en las transformaciones", "Conservazione delle informazioni di accessibilità nelle trasformazioni", "Behoud van toegankelijkheidsinformatie bij transformaties", "Preservação da informação de acessibilidade nas transformações", "Zachowanie informacji o dostępności w przekształceniach"),
                M("12.1.1", "Accessibility and compatibility features", "Erişilebilirlik ve uyumluluk özellikleri", "Barrierefreiheits- und Kompatibilitätsfunktionen", "Fonctions d'accessibilité et de compatibilité", "Funciones de accesibilidad y compatibilidad", "Funzionalità di accessibilità e compatibilità", "Toegankelijkheids- en compatibiliteitsfuncties", "Funcionalidades de acessibilidade e compatibilidade", "Funkcje dostępności i kompatybilności"),
                M("12.1.2", "Accessible documentation", "Erişilebilir belgeler (ürün)", "Barrierefreie Dokumentation (Produkt)", "Documentation accessible (produit)", "Documentación accesible (producto)", "Documentazione accessibile (prodotto)", "Toegankelijke documentatie (product)", "Documentação acessível (produto)", "Dostępna dokumentacja (produkt)"),
                M("12.2.2", "Information on accessibility and compatibility features", "Erişilebilirlik ve uyumluluk özellikleri hakkında bilgi", "Informationen zu Barrierefreiheits- und Kompatibilitätsfunktionen", "Informations sur les fonctions d'accessibilité et de compatibilité", "Información sobre las funciones de accesibilidad y compatibilidad", "Informazioni sulle funzionalità di accessibilità e compatibilità", "Informatie over toegankelijkheids- en compatibiliteitsfuncties", "Informação sobre as funcionalidades de acessibilidade e compatibilidade", "Informacje o funkcjach dostępności i kompatybilności"),
                M("12.2.3", "Effective communication", "Etkili iletişim", "Wirksame Kommunikation", "Communication efficace", "Comunicación eficaz", "Comunicazione efficace", "Doeltreffende communicatie", "Comunicação eficaz", "Skuteczna komunikacja"),
                M("12.2.4", "Accessible documentation", "Erişilebilir belgeler (destek hizmeti)", "Barrierefreie Dokumentation (Supportdienst)", "Documentation accessible (service d'assistance)", "Documentación accesible (servicio de soporte)", "Documentazione accessibile (servizio di assistenza)", "Toegankelijke documentatie (ondersteuningsdienst)", "Documentação acessível (serviço de apoio)", "Dostępna dokumentacja (usługa wsparcia)"),
            ]),
        new(
            "4.1.1",
            "2026-09",
            "2.2",
            "AA",
            "https://www.etsi.org/deliver/etsi_en/301500_301599/301549/04.01.01_60/en_301549v040101p.pdf",
            null,
            [
                .. Chapter9V4.Select(Web),
                M("5.2", "Activation of accessibility features", "Erişilebilirlik özelliklerini etkinleştirme", "Aktivierung von Barrierefreiheitsfunktionen", "Activation des fonctions d'accessibilité", "Activación de las funciones de accesibilidad", "Attivazione delle funzionalità di accessibilità", "Activering van toegankelijkheidsfuncties", "Ativação das funcionalidades de acessibilidade", "Aktywacja funkcji dostępności"),
                M("5.3", "Biometrics", "Biyometri", "Biometrie", "Biométrie", "Biometría", "Biometria", "Biometrie", "Biometria", "Biometria"),
                M("5.4", "Preservation of accessibility information during conversion", "Dönüştürmede erişilebilirlik bilgisinin korunması", "Erhalt von Barrierefreiheitsinformationen bei der Konvertierung", "Préservation des informations d'accessibilité lors de la conversion", "Conservación de la información de accesibilidad durante la conversión", "Conservazione delle informazioni di accessibilità durante la conversione", "Behoud van toegankelijkheidsinformatie bij conversie", "Preservação da informação de acessibilidade durante a conversão", "Zachowanie informacji o dostępności podczas konwersji"),
                M("5.10.1", "Content technology", "İçerik teknolojisi", "Inhaltstechnologie", "Technologie de contenu", "Tecnología de contenido", "Tecnologia dei contenuti", "Contenttechnologie", "Tecnologia de conteúdo", "Technologia treści"),
                M("5.10.2", "Accessible content creation", "Erişilebilir içerik oluşturma", "Erstellung barrierefreier Inhalte", "Création de contenu accessible", "Creación de contenido accesible", "Creazione di contenuti accessibili", "Creatie van toegankelijke content", "Criação de conteúdo acessível", "Tworzenie dostępnych treści"),
                M("5.10.3", "Preservation of accessibility information in transformations", "Dönüşümlerde erişilebilirlik bilgisinin korunması", "Erhalt von Barrierefreiheitsinformationen bei Umwandlungen", "Préservation des informations d'accessibilité lors des transformations", "Conservación de la información de accesibilidad en las transformaciones", "Conservazione delle informazioni di accessibilità nelle trasformazioni", "Behoud van toegankelijkheidsinformatie bij transformaties", "Preservação da informação de acessibilidade nas transformações", "Zachowanie informacji o dostępności w przekształceniach"),
                M("5.10.4", "Repair assistance", "Onarım yardımı", "Reparaturhilfe", "Aide à la réparation", "Asistencia para la reparación", "Assistenza alla riparazione", "Hulp bij herstel", "Assistência à reparação", "Pomoc w naprawie"),
                M("5.10.5", "Templates", "Şablonlar", "Vorlagen", "Modèles", "Plantillas", "Modelli", "Sjablonen", "Modelos", "Szablony"),
                M("7.1.1", "Subtitle playback", "Altyazı oynatma", "Wiedergabe von Untertiteln", "Lecture des sous-titres", "Reproducción de subtítulos", "Riproduzione dei sottotitoli", "Weergave van ondertitels", "Reprodução de legendas", "Odtwarzanie napisów"),
                M("7.1.2", "Subtitle synchronization", "Altyazı eşzamanlaması", "Synchronisation von Untertiteln", "Synchronisation des sous-titres", "Sincronización de subtítulos", "Sincronizzazione dei sottotitoli", "Synchronisatie van ondertitels", "Sincronização de legendas", "Synchronizacja napisów"),
                M("7.1.3", "Preservation of subtitles", "Altyazının korunması", "Erhalt von Untertiteln", "Préservation des sous-titres", "Conservación de los subtítulos", "Conservazione dei sottotitoli", "Behoud van ondertitels", "Preservação das legendas", "Zachowanie napisów"),
                M("7.1.4", "Subtitle characteristics", "Altyazı özellikleri", "Eigenschaften von Untertiteln", "Caractéristiques des sous-titres", "Características de los subtítulos", "Caratteristiche dei sottotitoli", "Kenmerken van ondertitels", "Características das legendas", "Cechy napisów"),
                M("7.1.5", "Spoken subtitles", "Sesli altyazılar", "Gesprochene Untertitel", "Sous-titres parlés", "Subtítulos hablados", "Sottotitoli parlati", "Gesproken ondertitels", "Legendas faladas", "Napisy mówione"),
                M("7.2.1", "Audio description playback", "Sesli betimleme oynatma", "Wiedergabe von Audiodeskription", "Lecture de l'audiodescription", "Reproducción de la audiodescripción", "Riproduzione dell'audiodescrizione", "Weergave van audiodescriptie", "Reprodução da audiodescrição", "Odtwarzanie audiodeskrypcji"),
                M("7.2.2", "Audio description synchronization", "Sesli betimleme eşzamanlaması", "Synchronisation von Audiodeskription", "Synchronisation de l'audiodescription", "Sincronización de la audiodescripción", "Sincronizzazione dell'audiodescrizione", "Synchronisatie van audiodescriptie", "Sincronização da audiodescrição", "Synchronizacja audiodeskrypcji"),
                M("7.2.3", "Preservation of audio description", "Sesli betimlemenin korunması", "Erhalt von Audiodeskription", "Préservation de l'audiodescription", "Conservación de la audiodescripción", "Conservazione dell'audiodescrizione", "Behoud van audiodescriptie", "Preservação da audiodescrição", "Zachowanie audiodeskrypcji"),
                M("7.3", "User control of audiovisual accessibility features", "Görsel-işitsel erişilebilirlik özelliklerinin kullanıcı denetimi", "Benutzersteuerung audiovisueller Barrierefreiheitsfunktionen", "Contrôle par l'utilisateur des fonctions d'accessibilité audiovisuelles", "Control de usuario de las funciones de accesibilidad audiovisual", "Controllo utente delle funzionalità di accessibilità audiovisive", "Gebruikersbediening van audiovisuele toegankelijkheidsfuncties", "Controlo pelo utilizador das funcionalidades de acessibilidade audiovisual", "Sterowanie przez użytkownika funkcjami dostępności audiowizualnej"),
                M("9.6", "WCAG conformance requirements", "WCAG uyum gereklilikleri", "WCAG-Konformitätsanforderungen", "Exigences de conformité aux WCAG", "Requisitos de conformidad con las WCAG", "Requisiti di conformità alle WCAG", "WCAG-conformiteitseisen", "Requisitos de conformidade com as WCAG", "Wymagania zgodności z WCAG"),
                M("9.7", "User preferences for web pages", "Web sayfaları için kullanıcı tercihleri", "Benutzereinstellungen für Webseiten", "Préférences de l'utilisateur pour les pages web", "Preferencias de usuario para páginas web", "Preferenze dell'utente per le pagine web", "Gebruikersvoorkeuren voor webpagina's", "Preferências do utilizador para páginas web", "Preferencje użytkownika dla stron internetowych"),
                M("10", "Non-web documents", "Web dışı belgeler", "Nicht-Web-Dokumente", "Documents non web", "Documentos no web", "Documenti non web", "Niet-webdocumenten", "Documentos não web", "Dokumenty inne niż internetowe"),
                M("12.1", "Accessible information about products", "Ürünler hakkında erişilebilir bilgi", "Barrierefreie Informationen über Produkte", "Informations accessibles sur les produits", "Información accesible sobre los productos", "Informazioni accessibili sui prodotti", "Toegankelijke informatie over producten", "Informação acessível sobre os produtos", "Dostępne informacje o produktach"),
                M("12.2", "Accessible information about services", "Hizmetler hakkında erişilebilir bilgi", "Barrierefreie Informationen über Dienstleistungen", "Informations accessibles sur les services", "Información accesible sobre los servicios", "Informazioni accessibili sui servizi", "Toegankelijke informatie over diensten", "Informação acessível sobre os serviços", "Dostępne informacje o usługach"),
                M("12.3", "Accessibility and compatibility features", "Erişilebilirlik ve uyumluluk özellikleri", "Barrierefreiheits- und Kompatibilitätsfunktionen", "Fonctions d'accessibilité et de compatibilité", "Funciones de accesibilidad y compatibilidad", "Funzionalità di accessibilità e compatibilità", "Toegankelijkheids- en compatibiliteitsfuncties", "Funcionalidades de acessibilidade e compatibilidade", "Funkcje dostępności i kompatybilności"),
            ]),
    ];

    private static readonly FrozenDictionary<string, En301549Version> ByVersion = All.ToFrozenDictionary(v => v.Version);

    /// <summary>The versions kept, as their numbers.</summary>
    public static IReadOnlyList<string> Versions { get; } = [.. All.Select(v => v.Version)];

    public static En301549Version Default => ByVersion[DefaultVersion];

    public static En301549Version? Find(string? version) => version is null ? null : ByVersion.GetValueOrDefault(version);

    /// <summary>
    /// The clause of chapter 9 that requires a WCAG success criterion in any version kept, for example <c>9.1.4.3</c>
    /// for <c>1.4.3</c>; null for a Level AAA criterion, which EN 301 549 does not require.
    /// </summary>
    public static string? ClauseFor(string wcag) =>
        All.Select(v => v.ClauseForCriterion(wcag)?.Number).FirstOrDefault(n => n is not null);

    /// <summary>The WCAG success criterion a clause of chapter 9 requires in any version kept; null for other clauses.</summary>
    public static string? CriterionFor(string clause) =>
        All.Select(v => v.Clause(clause)?.Wcag).FirstOrDefault(n => n is not null);

    /// <summary>The short name of a clause checked by hand in any version kept (the newest version's name); null for others.</summary>
    public static string? ManualClauseName(string clause, string language) =>
        All.Reverse().Select(v => v.Clause(clause)).FirstOrDefault(c => c is { Wcag: null }) is { Names: { } names }
            ? names.TryGetValue(language, out var name) ? name : names["en"]
            : null;

    /// <summary>Every clause checked by hand in any version kept, in clause order.</summary>
    public static IReadOnlyList<string> ManualClauses { get; } =
        [.. All.SelectMany(v => v.Clauses).Where(c => c.Wcag is null).Select(c => c.Number).Distinct().Order(Comparer<string>.Create(CompareClauses))];

    /// <summary>Every clause of chapter 9 that stands for a WCAG criterion in any version kept, in clause order.</summary>
    public static IReadOnlyList<string> WebClauses { get; } =
        [.. All.SelectMany(v => v.Clauses).Where(c => c.Wcag is not null).Select(c => c.Number).Distinct().Order(Comparer<string>.Create(CompareClauses))];

    /// <summary>
    /// The items of an audit against <paramref name="version"/>, in clause order: the WCAG success criteria of its
    /// chapter 9 as they are, and every other clause as an item checked by hand, numbered with the clause.
    /// </summary>
    public static IReadOnlyList<WcagCriterion> Items(En301549Version version) =>
    [
        .. version.Clauses
            .OrderBy(c => c.Number, Comparer<string>.Create(CompareClauses))
            .Select(c => c.Wcag is { } wcag ? WcagCatalog.Find(wcag)! : ManualItem(version, c)),
    ];

    /// <summary>Whether <paramref name="number"/> is a clause checked by hand only, not a WCAG success criterion.</summary>
    public static bool IsManualClause(En301549Version version, string number) => version.Clause(number) is { Wcag: null };

    /// <summary>Clause numbers sort part by part (9.1.4.3 before 9.1.4.10, 9.7 before 10, 10 before 12.1).</summary>
    public static int CompareClauses(string left, string right)
    {
        var a = left.Split('.');
        var b = right.Split('.');
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            var compared = int.TryParse(a[i], out var x) && int.TryParse(b[i], out var y)
                ? x.CompareTo(y)
                : string.CompareOrdinal(a[i], b[i]);
            if (compared != 0)
            {
                return compared;
            }
        }

        return a.Length.CompareTo(b.Length);
    }

    /// <summary>
    /// Compares the rule engine's own EN 301 549 tags with this mapping: every tag <c>EN-9.…</c> of a rule must name a
    /// clause kept here that requires one of the rule's WCAG criteria, or a void clause that stands for a Level AAA
    /// criterion of the rule, and a clause only version 4 has must come with the engine's version 4 tag. Empty when the
    /// engine and Eqlio agree.
    /// </summary>
    public static IReadOnlyList<string> CheckEngineTags(IEnumerable<EngineRule> rules)
    {
        var problems = new List<string>();
        foreach (var rule in rules)
        {
            foreach (var tag in rule.Tags.Where(t => t.StartsWith(EngineClauseTagPrefix, StringComparison.Ordinal) &&
                                                     !t.StartsWith(EngineStandardTag, StringComparison.Ordinal)))
            {
                var clause = tag[EngineClauseTagPrefix.Length..];
                if (!clause.StartsWith("9.", StringComparison.Ordinal))
                {
                    problems.Add($"Rule {rule.RuleId}: tag {tag} names a clause outside chapter 9.");
                    continue;
                }

                var wcag = CriterionFor(clause);
                if (wcag is null)
                {
                    // A void clause of chapter 9 keeps the number of a criterion EN 301 549 does not require (Level AAA).
                    var criterion = WcagCatalog.Find(clause[2..]);
                    if (criterion is not { Level: "AAA" } || !rule.Criteria.Contains(criterion.Number))
                    {
                        problems.Add($"Rule {rule.RuleId}: tag {tag} names no clause Eqlio maps to a WCAG criterion of the rule.");
                    }
                }
                else if (!rule.Criteria.Contains(wcag))
                {
                    problems.Add($"Rule {rule.RuleId}: tag {tag} stands for WCAG {wcag}, which the rule does not check ({string.Join(", ", rule.Criteria)}).");
                }
                else if (Default.Clause(clause) is null != rule.Tags.Contains(EngineVersion4Tag))
                {
                    // The engine marks rules for clauses new in version 4; Eqlio's versions must agree.
                    problems.Add(Default.Clause(clause) is null
                        ? $"Rule {rule.RuleId}: clause {clause} is new in version 4, but the rule lacks the tag {EngineVersion4Tag}."
                        : $"Rule {rule.RuleId}: the tag {EngineVersion4Tag} marks clause {clause} as new in version 4, but version {DefaultVersion} has it.");
                }
            }
        }

        return problems;
    }

    private static En301549Clause Web(string clause)
    {
        var wcag = clause[2..];
        if (WcagCatalog.Find(wcag) is null)
        {
            throw new InvalidOperationException($"Clause {clause} names no known WCAG success criterion.");
        }

        return new En301549Clause(clause, wcag);
    }

    private static En301549Clause M(
        string number, string en, string tr, string de, string fr, string es, string it, string nl, string pt, string pl) =>
        new(number, null, new Dictionary<string, string>
        {
            ["en"] = en, ["tr"] = tr, ["de"] = de, ["fr"] = fr, ["es"] = es, ["it"] = it, ["nl"] = nl, ["pt"] = pt, ["pl"] = pl,
        });

    /// <summary>A clause without a WCAG counterpart, shaped like a criterion so the checklist can hold its results.</summary>
    private static WcagCriterion ManualItem(En301549Version version, En301549Clause clause) =>
        new(clause.Number, string.Empty, version.Version, WcagAutomation.Manual, clause.Names!);
}
