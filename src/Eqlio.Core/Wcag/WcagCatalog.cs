using System.Collections.Frozen;

namespace Eqlio.Core.Wcag;

/// <summary>Every WCAG 2.2 success criterion, and 4.1.1 Parsing, which WCAG 2.0 and 2.1 still have.</summary>
/// <remarks>
/// <para>
/// English names: Web Content Accessibility Guidelines (WCAG) 2.2, https://www.w3.org/TR/WCAG22/.
/// Copyright © 2023 W3C®. This software includes material copied from or derived from that document.
/// </para>
/// <para>
/// W3C has published no authorized Turkish or German translation of WCAG 2.1 or 2.2, so the Turkish and German
/// names are Eqlio's own translations. The French names of the WCAG 2.1 criteria are from the W3C authorized French
/// translation of WCAG 2.1 (https://www.w3.org/Translations/WCAG21-fr/), with straight apostrophes. The French names
/// of the criteria new in WCAG 2.2 (2.4.11, 2.4.12, 2.4.13, 2.5.7, 2.5.8, 3.2.6, 3.3.7, 3.3.8, 3.3.9) and of 2.5.5,
/// which WCAG 2.2 renamed "Target Size (Enhanced)", are Eqlio's own translations. Only the English names are normative.
/// </para>
/// <para>
/// <see cref="WcagCriterion.Automation"/> says how much of a criterion the scans cover, with the rule engine's rules and
/// Eqlio's own keyboard and layout rules. The rule catalog test checks it against those rules, so a new engine version that adds or drops a rule for a criterion fails the
/// tests until the status here is updated.
/// </para>
/// </remarks>
public static class WcagCatalog
{
    public static readonly IReadOnlyList<string> Levels = ["A", "AA", "AAA"];

    public static readonly IReadOnlyList<string> Versions = ["2.0", "2.1", "2.2"];

    public static readonly IReadOnlyList<WcagCriterion> All =
    [
        C("1.1.1", "A", "2.0", WcagAutomation.Partial, "Non-text Content", "Metin Dışı İçerik", "Nicht-Text-Inhalt", "Contenu non textuel"),
        C("1.2.1", "A", "2.0", WcagAutomation.Manual, "Audio-only and Video-only (Prerecorded)", "Yalnızca Ses ve Yalnızca Video (Önceden Kaydedilmiş)", "Reine Audio- und Videoinhalte (aufgezeichnet)", "Contenus seulement audio et seulement vidéo (pré-enregistrés)"),
        C("1.2.2", "A", "2.0", WcagAutomation.Partial, "Captions (Prerecorded)", "Altyazılar (Önceden Kaydedilmiş)", "Untertitel (aufgezeichnet)", "Sous-titres (pré-enregistrés)"),
        C("1.2.3", "A", "2.0", WcagAutomation.Manual, "Audio Description or Media Alternative (Prerecorded)", "Sesli Betimleme veya Medya Alternatifi (Önceden Kaydedilmiş)", "Audiodeskription oder Medienalternative (aufgezeichnet)", "Audio-description ou version de remplacement pour un média temporel (pré-enregistré)"),
        C("1.2.4", "AA", "2.0", WcagAutomation.Manual, "Captions (Live)", "Altyazılar (Canlı)", "Untertitel (live)", "Sous-titres (en direct)"),
        C("1.2.5", "AA", "2.0", WcagAutomation.Manual, "Audio Description (Prerecorded)", "Sesli Betimleme (Önceden Kaydedilmiş)", "Audiodeskription (aufgezeichnet)", "Audio-description (pré-enregistrée)"),
        C("1.2.6", "AAA", "2.0", WcagAutomation.Manual, "Sign Language (Prerecorded)", "İşaret Dili (Önceden Kaydedilmiş)", "Gebärdensprache (aufgezeichnet)", "Langue des signes (pré-enregistrée)"),
        C("1.2.7", "AAA", "2.0", WcagAutomation.Manual, "Extended Audio Description (Prerecorded)", "Genişletilmiş Sesli Betimleme (Önceden Kaydedilmiş)", "Erweiterte Audiodeskription (aufgezeichnet)", "Audio-description étendue (pré-enregistrée)"),
        C("1.2.8", "AAA", "2.0", WcagAutomation.Manual, "Media Alternative (Prerecorded)", "Medya Alternatifi (Önceden Kaydedilmiş)", "Medienalternative (aufgezeichnet)", "Version de remplacement pour un média temporel (pré-enregistrée)"),
        C("1.2.9", "AAA", "2.0", WcagAutomation.Manual, "Audio-only (Live)", "Yalnızca Ses (Canlı)", "Reiner Audioinhalt (live)", "Seulement audio (en direct)"),
        C("1.3.1", "A", "2.0", WcagAutomation.Partial, "Info and Relationships", "Bilgi ve İlişkiler", "Info und Beziehungen", "Information et relations"),
        C("1.3.2", "A", "2.0", WcagAutomation.Manual, "Meaningful Sequence", "Anlamlı Sıra", "Bedeutungstragende Reihenfolge", "Ordre séquentiel logique"),
        C("1.3.3", "A", "2.0", WcagAutomation.Manual, "Sensory Characteristics", "Duyusal Özellikler", "Sensorische Eigenschaften", "Caractéristiques sensorielles"),
        C("1.3.4", "AA", "2.1", WcagAutomation.Manual, "Orientation", "Ekran Yönü", "Bildschirmausrichtung", "Orientation"),
        C("1.3.5", "AA", "2.1", WcagAutomation.Partial, "Identify Input Purpose", "Girdi Amacını Belirleme", "Bestimmung des Eingabezwecks", "Identifier la finalité de la saisie"),
        C("1.3.6", "AAA", "2.1", WcagAutomation.Manual, "Identify Purpose", "Amacı Belirleme", "Bestimmung des Zwecks", "Identifier la fonction"),
        C("1.4.1", "A", "2.0", WcagAutomation.Partial, "Use of Color", "Renk Kullanımı", "Benutzung von Farbe", "Utilisation de la couleur"),
        C("1.4.2", "A", "2.0", WcagAutomation.Partial, "Audio Control", "Ses Denetimi", "Audio-Steuerung", "Contrôle du son"),
        C("1.4.3", "AA", "2.0", WcagAutomation.Automated, "Contrast (Minimum)", "Kontrast (En Az)", "Kontrast (Minimum)", "Contraste (minimum)"),
        C("1.4.4", "AA", "2.0", WcagAutomation.Partial, "Resize Text", "Metni Yeniden Boyutlandırma", "Textgröße ändern", "Redimensionnement du texte"),
        C("1.4.5", "AA", "2.0", WcagAutomation.Manual, "Images of Text", "Metin Görselleri", "Bilder von Text", "Texte sous forme d'image"),
        C("1.4.6", "AAA", "2.0", WcagAutomation.Partial, "Contrast (Enhanced)", "Kontrast (Geliştirilmiş)", "Kontrast (erhöht)", "Contraste (amélioré)"),
        C("1.4.7", "AAA", "2.0", WcagAutomation.Manual, "Low or No Background Audio", "Düşük Arka Plan Sesi veya Arka Plan Sesi Olmaması", "Leiser oder kein Hintergrundton", "Arrière-plan sonore de faible volume ou absent"),
        C("1.4.8", "AAA", "2.0", WcagAutomation.Manual, "Visual Presentation", "Görsel Sunum", "Visuelle Darstellung", "Présentation visuelle"),
        C("1.4.9", "AAA", "2.0", WcagAutomation.Manual, "Images of Text (No Exception)", "Metin Görselleri (İstisnasız)", "Bilder von Text (ohne Ausnahme)", "Texte sous forme d'image (sans exception)"),
        C("1.4.10", "AA", "2.1", WcagAutomation.Partial, "Reflow", "Yeniden Akış", "Umfluss (Reflow)", "Redistribution"),
        C("1.4.11", "AA", "2.1", WcagAutomation.Manual, "Non-text Contrast", "Metin Dışı Kontrast", "Nicht-Text-Kontrast", "Contraste du contenu non textuel"),
        C("1.4.12", "AA", "2.1", WcagAutomation.Partial, "Text Spacing", "Metin Aralığı", "Textabstand", "Espacement du texte"),
        C("1.4.13", "AA", "2.1", WcagAutomation.Manual, "Content on Hover or Focus", "Üzerine Gelince veya Odaklanınca Görünen İçerik", "Inhalt bei Hover oder Fokus", "Contenu au survol ou au focus"),
        C("2.1.1", "A", "2.0", WcagAutomation.Partial, "Keyboard", "Klavye", "Tastatur", "Clavier"),
        C("2.1.2", "A", "2.0", WcagAutomation.Partial, "No Keyboard Trap", "Klavye Tuzağı Olmaması", "Keine Tastaturfalle", "Pas de piège au clavier"),
        C("2.1.3", "AAA", "2.0", WcagAutomation.Partial, "Keyboard (No Exception)", "Klavye (İstisnasız)", "Tastatur (ohne Ausnahme)", "Clavier (pas d'exception)"),
        C("2.1.4", "A", "2.1", WcagAutomation.Manual, "Character Key Shortcuts", "Karakter Tuşu Kısayolları", "Tastaturkurzbefehle mit Zeichentasten", "Raccourcis clavier utilisant des caractères"),
        C("2.2.1", "A", "2.0", WcagAutomation.Partial, "Timing Adjustable", "Ayarlanabilir Süre", "Zeitbegrenzung anpassbar", "Réglage du délai"),
        C("2.2.2", "A", "2.0", WcagAutomation.Partial, "Pause, Stop, Hide", "Duraklatma, Durdurma, Gizleme", "Pausieren, Beenden, Ausblenden", "Mettre en pause, arrêter, masquer"),
        C("2.2.3", "AAA", "2.0", WcagAutomation.Manual, "No Timing", "Süre Sınırı Olmaması", "Keine Zeitbegrenzung", "Pas de délai d'exécution"),
        C("2.2.4", "AAA", "2.0", WcagAutomation.Partial, "Interruptions", "Kesintiler", "Unterbrechungen", "Interruptions"),
        C("2.2.5", "AAA", "2.0", WcagAutomation.Manual, "Re-authenticating", "Yeniden Kimlik Doğrulama", "Erneute Authentifizierung", "Nouvelle authentification"),
        C("2.2.6", "AAA", "2.1", WcagAutomation.Manual, "Timeouts", "Zaman Aşımları", "Zeitüberschreitungen", "Délais d'expiration"),
        C("2.3.1", "A", "2.0", WcagAutomation.Manual, "Three Flashes or Below Threshold", "Üç Yanıp Sönme veya Eşiğin Altında", "Dreimaliges Blitzen oder unter dem Grenzwert", "Pas plus de trois flashs ou sous le seuil critique"),
        C("2.3.2", "AAA", "2.0", WcagAutomation.Manual, "Three Flashes", "Üç Yanıp Sönme", "Dreimaliges Blitzen", "Trois flashs"),
        C("2.3.3", "AAA", "2.1", WcagAutomation.Manual, "Animation from Interactions", "Etkileşimden Kaynaklanan Animasyon", "Animation durch Interaktionen", "Animation résultant d'interactions"),
        C("2.4.1", "A", "2.0", WcagAutomation.Partial, "Bypass Blocks", "Blokları Atlama", "Blöcke umgehen", "Contourner des blocs"),
        C("2.4.2", "A", "2.0", WcagAutomation.Partial, "Page Titled", "Sayfa Başlığı", "Seitentitel", "Titre de page"),
        C("2.4.3", "A", "2.0", WcagAutomation.Partial, "Focus Order", "Odak Sırası", "Fokusreihenfolge", "Parcours du focus"),
        C("2.4.4", "A", "2.0", WcagAutomation.Partial, "Link Purpose (In Context)", "Bağlantı Amacı (Bağlam İçinde)", "Linkzweck (im Kontext)", "Fonction du lien (selon le contexte)"),
        C("2.4.5", "AA", "2.0", WcagAutomation.Manual, "Multiple Ways", "Birden Çok Yol", "Mehrere Wege", "Accès multiples"),
        C("2.4.6", "AA", "2.0", WcagAutomation.Manual, "Headings and Labels", "Başlıklar ve Etiketler", "Überschriften und Beschriftungen", "En-têtes et étiquettes"),
        C("2.4.7", "AA", "2.0", WcagAutomation.Partial, "Focus Visible", "Görünür Odak", "Sichtbarer Fokus", "Visibilité du focus"),
        C("2.4.8", "AAA", "2.0", WcagAutomation.Manual, "Location", "Konum", "Position", "Localisation"),
        C("2.4.9", "AAA", "2.0", WcagAutomation.Partial, "Link Purpose (Link Only)", "Bağlantı Amacı (Yalnızca Bağlantı)", "Linkzweck (nur Link)", "Fonction du lien (lien uniquement)"),
        C("2.4.10", "AAA", "2.0", WcagAutomation.Manual, "Section Headings", "Bölüm Başlıkları", "Abschnittsüberschriften", "En-têtes de section"),
        C("2.4.11", "AA", "2.2", WcagAutomation.Partial, "Focus Not Obscured (Minimum)", "Odak Gizlenmemeli (En Az)", "Fokus nicht verdeckt (Minimum)", "Focus non masqué (minimum)"),
        C("2.4.12", "AAA", "2.2", WcagAutomation.Manual, "Focus Not Obscured (Enhanced)", "Odak Gizlenmemeli (Geliştirilmiş)", "Fokus nicht verdeckt (erweitert)", "Focus non masqué (amélioré)"),
        C("2.4.13", "AAA", "2.2", WcagAutomation.Manual, "Focus Appearance", "Odak Görünümü", "Fokus-Erscheinungsbild", "Apparence du focus"),
        C("2.5.1", "A", "2.1", WcagAutomation.Manual, "Pointer Gestures", "İşaretçi Hareketleri", "Zeigergesten", "Gestes pour le contrôle du pointeur"),
        C("2.5.2", "A", "2.1", WcagAutomation.Manual, "Pointer Cancellation", "İşaretçi İptali", "Zeigeraufhebung", "Annulation de l'action du pointeur"),
        C("2.5.3", "A", "2.1", WcagAutomation.Partial, "Label in Name", "Addaki Etiket", "Beschriftung im Namen", "Étiquette dans le nom"),
        C("2.5.4", "A", "2.1", WcagAutomation.Manual, "Motion Actuation", "Hareketle Çalıştırma", "Auslösung durch Bewegung", "Activation par le mouvement"),
        C("2.5.5", "AAA", "2.1", WcagAutomation.Manual, "Target Size (Enhanced)", "Hedef Boyutu (Geliştirilmiş)", "Zielgröße (erweitert)", "Taille de la cible (améliorée)"),
        C("2.5.6", "AAA", "2.1", WcagAutomation.Manual, "Concurrent Input Mechanisms", "Eş Zamanlı Girdi Yöntemleri", "Gleichzeitige Eingabemechanismen", "Modalités d'entrées concurrentes"),
        C("2.5.7", "AA", "2.2", WcagAutomation.Manual, "Dragging Movements", "Sürükleme Hareketleri", "Ziehbewegungen", "Mouvements de glissement"),
        C("2.5.8", "AA", "2.2", WcagAutomation.Partial, "Target Size (Minimum)", "Hedef Boyutu (En Az)", "Zielgröße (Minimum)", "Taille de la cible (minimum)"),
        C("3.1.1", "A", "2.0", WcagAutomation.Automated, "Language of Page", "Sayfanın Dili", "Sprache der Seite", "Langue de la page"),
        C("3.1.2", "AA", "2.0", WcagAutomation.Partial, "Language of Parts", "Bölümlerin Dili", "Sprache von Teilen", "Langue d'un passage"),
        C("3.1.3", "AAA", "2.0", WcagAutomation.Manual, "Unusual Words", "Alışılmadık Sözcükler", "Ungewöhnliche Wörter", "Mots rares"),
        C("3.1.4", "AAA", "2.0", WcagAutomation.Manual, "Abbreviations", "Kısaltmalar", "Abkürzungen", "Abréviations"),
        C("3.1.5", "AAA", "2.0", WcagAutomation.Manual, "Reading Level", "Okuma Düzeyi", "Leseniveau", "Niveau de lecture"),
        C("3.1.6", "AAA", "2.0", WcagAutomation.Manual, "Pronunciation", "Telaffuz", "Aussprache", "Prononciation"),
        C("3.2.1", "A", "2.0", WcagAutomation.Manual, "On Focus", "Odaklanınca", "Bei Fokus", "Au focus"),
        C("3.2.2", "A", "2.0", WcagAutomation.Manual, "On Input", "Girdi Yapılınca", "Bei Eingabe", "À la saisie"),
        C("3.2.3", "AA", "2.0", WcagAutomation.Manual, "Consistent Navigation", "Tutarlı Gezinme", "Konsistente Navigation", "Navigation cohérente"),
        C("3.2.4", "AA", "2.0", WcagAutomation.Manual, "Consistent Identification", "Tutarlı Tanımlama", "Konsistente Identifikation", "Identification cohérente"),
        C("3.2.5", "AAA", "2.0", WcagAutomation.Partial, "Change on Request", "İstek Üzerine Değişiklik", "Änderung auf Anfrage", "Changement à la demande"),
        C("3.2.6", "A", "2.2", WcagAutomation.Manual, "Consistent Help", "Tutarlı Yardım", "Konsistente Hilfe", "Aide cohérente"),
        C("3.3.1", "A", "2.0", WcagAutomation.Manual, "Error Identification", "Hata Tanımlama", "Fehlererkennung", "Identification des erreurs"),
        C("3.3.2", "A", "2.0", WcagAutomation.Partial, "Labels or Instructions", "Etiketler veya Talimatlar", "Beschriftungen oder Anweisungen", "Étiquettes ou instructions"),
        C("3.3.3", "AA", "2.0", WcagAutomation.Manual, "Error Suggestion", "Hata Önerisi", "Korrekturvorschlag bei Fehlern", "Suggestion après une erreur"),
        C("3.3.4", "AA", "2.0", WcagAutomation.Manual, "Error Prevention (Legal, Financial, Data)", "Hata Önleme (Hukuki, Mali, Veri)", "Fehlervermeidung (rechtlich, finanziell, Daten)", "Prévention des erreurs (juridiques, financières, de données)"),
        C("3.3.5", "AAA", "2.0", WcagAutomation.Manual, "Help", "Yardım", "Hilfe", "Aide"),
        C("3.3.6", "AAA", "2.0", WcagAutomation.Manual, "Error Prevention (All)", "Hata Önleme (Tümü)", "Fehlervermeidung (alle)", "Prévention des erreurs (toutes)"),
        C("3.3.7", "A", "2.2", WcagAutomation.Manual, "Redundant Entry", "Yinelenen Giriş", "Redundante Eingabe", "Saisie redondante"),
        C("3.3.8", "AA", "2.2", WcagAutomation.Manual, "Accessible Authentication (Minimum)", "Erişilebilir Kimlik Doğrulama (En Az)", "Barrierefreie Authentifizierung (Minimum)", "Authentification accessible (minimum)"),
        C("3.3.9", "AAA", "2.2", WcagAutomation.Manual, "Accessible Authentication (Enhanced)", "Erişilebilir Kimlik Doğrulama (Geliştirilmiş)", "Barrierefreie Authentifizierung (erweitert)", "Authentification accessible (améliorée)"),
        C("4.1.1", "A", "2.0", WcagAutomation.Manual, "Parsing", "Ayrıştırma", "Syntaxanalyse", "Analyse syntaxique", removedIn: "2.2"),
        C("4.1.2", "A", "2.0", WcagAutomation.Partial, "Name, Role, Value", "Ad, Rol, Değer", "Name, Rolle, Wert", "Nom, rôle et valeur"),
        C("4.1.3", "AA", "2.1", WcagAutomation.Manual, "Status Messages", "Durum Mesajları", "Statusmeldungen", "Messages d'état"),
    ];

    private static readonly FrozenDictionary<string, WcagCriterion> ByNumber = All.ToFrozenDictionary(c => c.Number);

    private static readonly FrozenDictionary<string, WcagCriterion> ByTag = All.ToFrozenDictionary(c => c.Tag);

    public static WcagCriterion? Find(string number) => ByNumber.GetValueOrDefault(number);

    /// <summary>The criterion a rule engine tag such as <c>wcag1412</c> names, if any.</summary>
    public static WcagCriterion? FromTag(string tag) => ByTag.GetValueOrDefault(tag);

    /// <summary>Whether <paramref name="tag"/> names a success criterion (<c>wcag</c> followed by digits only).</summary>
    public static bool IsCriterionTag(string tag) =>
        tag.Length > 4 && tag.StartsWith("wcag", StringComparison.Ordinal) && tag.AsSpan(4).IndexOfAnyExceptInRange('0', '9') < 0;

    /// <summary>The criteria a project testing against <paramref name="version"/> at <paramref name="level"/> includes.</summary>
    public static IEnumerable<WcagCriterion> For(string version, string level) => All.Where(c => c.AppliesTo(version, level));

    public static int LevelRank(string level) => level switch
    {
        "A" => 1,
        "AA" => 2,
        "AAA" => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown WCAG level."),
    };

    public static int CompareVersions(string left, string right) => Version.Parse(left).CompareTo(Version.Parse(right));

    /// <summary>Numbers sort by principle, guideline and criterion (1.4.3 before 1.4.10).</summary>
    public static int CompareNumbers(string left, string right) => Audits.Europe.En301549.CompareClauses(left, right);

    private static WcagCriterion C(
        string number, string level, string version, WcagAutomation automation, string en, string tr, string de, string fr,
        string? removedIn = null) =>
        new(number, level, version, automation, new Dictionary<string, string> { ["en"] = en, ["tr"] = tr, ["de"] = de, ["fr"] = fr }, removedIn);
}
