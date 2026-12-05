using System.Collections.Frozen;
using System.Globalization;

namespace Eqlio.Core.Alerts;

/// <summary>
/// The fixed text of alert e-mails in English, Turkish, German and French, chosen by the project's language. Severity names,
/// dates, the score note and scan problems come from <see cref="Reports.ReportText"/>, so they read as in reports.
/// </summary>
public sealed class AlertText
{
    private readonly FrozenDictionary<string, string> _texts;

    private AlertText(string language, Dictionary<string, string> texts)
    {
        Language = language;
        _texts = texts.ToFrozenDictionary();
        Report = Reports.ReportText.For(language);
    }

    public string Language { get; }

    public Reports.ReportText Report { get; }

    public CultureInfo Culture => Report.Culture;

    public static AlertText For(string? language) => language switch
    {
        "tr" => Turkish,
        "de" => German,
        "fr" => French,
        _ => English,
    };

    public string this[string key, params object?[] args] =>
        args.Length == 0 ? _texts[key] : string.Format(Culture, _texts[key], args);

    /// <summary>The keys of one language, for checking that every language has the same.</summary>
    public IReadOnlyCollection<string> Keys => _texts.Keys;

    public static readonly AlertText English = new("en", new Dictionary<string, string>
    {
        ["subject.failed"] = "{0}: the scan failed",
        ["subject.new.critical"] = "{0}: new critical issues ({1})",
        ["subject.new.serious"] = "{0}: new critical or serious issues ({1})",
        ["subject.scoreDrop"] = "{0}: the score fell from {1} to {2}",
        ["subject.test"] = "Eqlio: test message",
        ["heading"] = "Scan of {0}",
        ["intro.completed"] = "Eqlio finished a scan of {0} that started on {1}.",
        ["intro.failed"] = "A scan of {0} that started on {1} did not complete.",
        ["failed.heading"] = "The scan failed",
        ["new.heading"] = "New issues ({0})",
        ["new.critical"] = "Critical issues that the scan before did not find.",
        ["new.serious"] = "Critical and serious issues that the scan before did not find.",
        ["new.caption"] = "New issues, most severe first",
        ["new.rule"] = "Rule",
        ["new.pages"] = "Pages",
        ["new.change"] = "Change",
        ["change.new"] = "New",
        ["change.reopened"] = "Found again",
        ["new.more"] = "And {0} more.",
        ["score.heading"] = "Score",
        ["score.drop"] = "The accessibility score fell from {0} to {1}, by {2} points, against the scan before.",
        ["open"] = "Open the scan in Eqlio",
        ["openWithoutLink"] = "Open the scan in Eqlio to see the details.",
        ["footer"] = "You receive this e-mail because your address is on the alert list of the project {0}. The list is on the project's page in Eqlio.",
        ["test.heading"] = "Test message",
        ["test.body"] = "This message checks the mail settings of Eqlio. If you can read it, alerts can be sent through this mail server.",
        ["subject.invitation"] = "You are invited to Eqlio",
        ["invitation.heading"] = "Invitation to Eqlio",
        ["invitation.body"] = "{0} has invited you to Eqlio as {1}. Choose a password to set up your account.",
        ["invitation.open"] = "Set up your account",
        ["invitation.expires"] = "The link works once, until {0}. If it has expired, ask for a new one.",
        ["invitation.ignore"] = "If you did not expect this invitation, you can ignore this message.",
        ["role.owner"] = "owner",
        ["role.admin"] = "administrator",
        ["role.member"] = "member",
        ["role.viewer"] = "viewer",
        ["subject.issueAssigned"] = "{0}: an issue was assigned to you",
        ["subject.issueMentioned"] = "{0}: you were mentioned in a comment",
        ["issue.assigned.heading"] = "An issue was assigned to you",
        ["issue.assigned.body"] = "{0} assigned this issue of the project {1} to you:",
        ["issue.mentioned.heading"] = "You were mentioned in a comment",
        ["issue.mentioned.body"] = "{0} mentioned you in a comment on this issue of the project {1}:",
        ["issue.comment"] = "The comment:",
        ["issue.someone"] = "Someone",
        ["issue.open"] = "Open the issue in Eqlio",
        ["issue.openWithoutLink"] = "Open the issue in Eqlio to see the details.",
        ["issue.footer"] = "You receive this e-mail because e-mails about issues are on in your Eqlio account. You can turn them off in your account's notification settings.",
    });

    public static readonly AlertText Turkish = new("tr", new Dictionary<string, string>
    {
        ["subject.failed"] = "{0}: tarama başarısız oldu",
        ["subject.new.critical"] = "{0}: yeni kritik sorunlar ({1})",
        ["subject.new.serious"] = "{0}: yeni kritik veya ciddi sorunlar ({1})",
        ["subject.scoreDrop"] = "{0}: puan {1} değerinden {2} değerine düştü",
        ["subject.test"] = "Eqlio: deneme iletisi",
        ["heading"] = "{0} taraması",
        ["intro.completed"] = "Eqlio, {1} tarihinde başlayan {0} taramasını bitirdi.",
        ["intro.failed"] = "{1} tarihinde başlayan {0} taraması tamamlanamadı.",
        ["failed.heading"] = "Tarama başarısız oldu",
        ["new.heading"] = "Yeni sorunlar ({0})",
        ["new.critical"] = "Önceki taramanın bulmadığı kritik sorunlar.",
        ["new.serious"] = "Önceki taramanın bulmadığı kritik ve ciddi sorunlar.",
        ["new.caption"] = "Yeni sorunlar, en ciddisi önce",
        ["new.rule"] = "Kural",
        ["new.pages"] = "Sayfa",
        ["new.change"] = "Değişim",
        ["change.new"] = "Yeni",
        ["change.reopened"] = "Yeniden çıktı",
        ["new.more"] = "{0} sorun daha var.",
        ["score.heading"] = "Puan",
        ["score.drop"] = "Erişilebilirlik puanı önceki taramaya göre {0} değerinden {1} değerine, {2} puan düştü.",
        ["open"] = "Taramayı Eqlio'da aç",
        ["openWithoutLink"] = "Ayrıntılar için taramayı Eqlio'da açın.",
        ["footer"] = "Bu e-postayı, adresiniz {0} projesinin uyarı listesinde olduğu için alıyorsunuz. Liste, projenin Eqlio'daki sayfasındadır.",
        ["test.heading"] = "Deneme iletisi",
        ["test.body"] = "Bu ileti Eqlio'nun e-posta ayarlarını sınar. Okuyabiliyorsanız uyarılar bu e-posta sunucusu üzerinden gönderilebilir.",
        ["subject.invitation"] = "Eqlio'ya davet edildiniz",
        ["invitation.heading"] = "Eqlio daveti",
        ["invitation.body"] = "{0} sizi Eqlio'ya {1} olarak davet etti. Hesabınızı kurmak için bir parola belirleyin.",
        ["invitation.open"] = "Hesabınızı kurun",
        ["invitation.expires"] = "Bağlantı bir kez ve {0} tarihine kadar çalışır. Süresi dolduysa yenisini isteyin.",
        ["invitation.ignore"] = "Bu daveti beklemiyorduysanız iletiyi yok sayabilirsiniz.",
        ["role.owner"] = "sahip",
        ["role.admin"] = "yönetici",
        ["role.member"] = "üye",
        ["role.viewer"] = "izleyici",
        ["subject.issueAssigned"] = "{0}: size bir sorun atandı",
        ["subject.issueMentioned"] = "{0}: bir yorumda adınız geçti",
        ["issue.assigned.heading"] = "Size bir sorun atandı",
        ["issue.assigned.body"] = "{0}, {1} projesindeki bu sorunu size atadı:",
        ["issue.mentioned.heading"] = "Bir yorumda adınız geçti",
        ["issue.mentioned.body"] = "{0}, {1} projesindeki bu sorunun bir yorumunda adınızı andı:",
        ["issue.comment"] = "Yorum:",
        ["issue.someone"] = "Biri",
        ["issue.open"] = "Sorunu Eqlio'da açın",
        ["issue.openWithoutLink"] = "Ayrıntılar için sorunu Eqlio'da açın.",
        ["issue.footer"] = "Bu e-postayı, Eqlio hesabınızda sorun e-postaları açık olduğu için alıyorsunuz. Hesabınızın bildirim ayarlarından kapatabilirsiniz.",
    });

    public static readonly AlertText German = new("de", new Dictionary<string, string>
    {
        ["subject.failed"] = "{0}: Die Prüfung ist fehlgeschlagen",
        ["subject.new.critical"] = "{0}: neue kritische Probleme ({1})",
        ["subject.new.serious"] = "{0}: neue kritische oder schwerwiegende Probleme ({1})",
        ["subject.scoreDrop"] = "{0}: Der Wert ist von {1} auf {2} gefallen",
        ["subject.test"] = "Eqlio: Testnachricht",
        ["heading"] = "Prüfung von {0}",
        ["intro.completed"] = "Eqlio hat eine Prüfung von {0} abgeschlossen, die am {1} begonnen hat.",
        ["intro.failed"] = "Eine Prüfung von {0}, die am {1} begonnen hat, wurde nicht abgeschlossen.",
        ["failed.heading"] = "Die Prüfung ist fehlgeschlagen",
        ["new.heading"] = "Neue Probleme ({0})",
        ["new.critical"] = "Kritische Probleme, die die vorige Prüfung nicht gefunden hat.",
        ["new.serious"] = "Kritische und schwerwiegende Probleme, die die vorige Prüfung nicht gefunden hat.",
        ["new.caption"] = "Neue Probleme, die schwersten zuerst",
        ["new.rule"] = "Regel",
        ["new.pages"] = "Seiten",
        ["new.change"] = "Änderung",
        ["change.new"] = "Neu",
        ["change.reopened"] = "Wieder gefunden",
        ["new.more"] = "Und {0} weitere.",
        ["score.heading"] = "Wert",
        ["score.drop"] = "Der Barrierefreiheitswert ist gegenüber der vorigen Prüfung von {0} auf {1} gefallen, um {2} Punkte.",
        ["open"] = "Prüfung in Eqlio öffnen",
        ["openWithoutLink"] = "Öffnen Sie die Prüfung in Eqlio, um die Einzelheiten zu sehen.",
        ["footer"] = "Sie erhalten diese E-Mail, weil Ihre Adresse auf der Benachrichtigungsliste des Projekts {0} steht. Die Liste finden Sie auf der Projektseite in Eqlio.",
        ["test.heading"] = "Testnachricht",
        ["test.body"] = "Diese Nachricht prüft die E-Mail-Einstellungen von Eqlio. Wenn Sie sie lesen können, lassen sich Benachrichtigungen über diesen Mailserver senden.",
        ["subject.invitation"] = "Einladung zu Eqlio",
        ["invitation.heading"] = "Einladung zu Eqlio",
        ["invitation.body"] = "{0} hat Sie als {1} zu Eqlio eingeladen. Wählen Sie ein Passwort, um Ihr Konto einzurichten.",
        ["invitation.open"] = "Konto einrichten",
        ["invitation.expires"] = "Der Link funktioniert einmal und bis {0}. Ist er abgelaufen, bitten Sie um einen neuen.",
        ["invitation.ignore"] = "Wenn Sie diese Einladung nicht erwartet haben, können Sie diese Nachricht ignorieren.",
        ["role.owner"] = "Inhaber",
        ["role.admin"] = "Administrator",
        ["role.member"] = "Mitglied",
        ["role.viewer"] = "Betrachter",
        ["subject.issueAssigned"] = "{0}: Ihnen wurde ein Problem zugewiesen",
        ["subject.issueMentioned"] = "{0}: Sie wurden in einem Kommentar erwähnt",
        ["issue.assigned.heading"] = "Ihnen wurde ein Problem zugewiesen",
        ["issue.assigned.body"] = "{0} hat Ihnen dieses Problem des Projekts {1} zugewiesen:",
        ["issue.mentioned.heading"] = "Sie wurden in einem Kommentar erwähnt",
        ["issue.mentioned.body"] = "{0} hat Sie in einem Kommentar zu diesem Problem des Projekts {1} erwähnt:",
        ["issue.comment"] = "Der Kommentar:",
        ["issue.someone"] = "Jemand",
        ["issue.open"] = "Problem in Eqlio öffnen",
        ["issue.openWithoutLink"] = "Öffnen Sie das Problem in Eqlio, um die Einzelheiten zu sehen.",
        ["issue.footer"] = "Sie erhalten diese E-Mail, weil E-Mails zu Problemen in Ihrem Eqlio-Konto eingeschaltet sind. Sie können sie in den Benachrichtigungseinstellungen Ihres Kontos ausschalten.",
    });

    public static readonly AlertText French = new("fr", new Dictionary<string, string>
    {
        ["subject.failed"] = "{0} : l'analyse a échoué",
        ["subject.new.critical"] = "{0} : nouveaux problèmes critiques ({1})",
        ["subject.new.serious"] = "{0} : nouveaux problèmes critiques ou graves ({1})",
        ["subject.scoreDrop"] = "{0} : le score est passé de {1} à {2}",
        ["subject.test"] = "Eqlio : message de test",
        ["heading"] = "Analyse de {0}",
        ["intro.completed"] = "Eqlio a terminé une analyse de {0} commencée le {1}.",
        ["intro.failed"] = "Une analyse de {0} commencée le {1} n'a pas abouti.",
        ["failed.heading"] = "L'analyse a échoué",
        ["new.heading"] = "Nouveaux problèmes ({0})",
        ["new.critical"] = "Problèmes critiques que l'analyse précédente n'avait pas trouvés.",
        ["new.serious"] = "Problèmes critiques et graves que l'analyse précédente n'avait pas trouvés.",
        ["new.caption"] = "Nouveaux problèmes, les plus graves en premier",
        ["new.rule"] = "Règle",
        ["new.pages"] = "Pages",
        ["new.change"] = "Évolution",
        ["change.new"] = "Nouveau",
        ["change.reopened"] = "Réapparu",
        ["new.more"] = "Et {0} de plus.",
        ["score.heading"] = "Score",
        ["score.drop"] = "Le score d'accessibilité est passé de {0} à {1}, soit {2} points de moins que lors de l'analyse précédente.",
        ["open"] = "Ouvrir l'analyse dans Eqlio",
        ["openWithoutLink"] = "Ouvrez l'analyse dans Eqlio pour voir les détails.",
        ["footer"] = "Vous recevez cet e-mail parce que votre adresse figure dans la liste d'alertes du projet {0}. Cette liste se trouve sur la page du projet dans Eqlio.",
        ["test.heading"] = "Message de test",
        ["test.body"] = "Ce message vérifie les paramètres de messagerie d'Eqlio. Si vous pouvez le lire, les alertes peuvent être envoyées par ce serveur de messagerie.",
        ["subject.invitation"] = "Vous êtes invité à rejoindre Eqlio",
        ["invitation.heading"] = "Invitation à rejoindre Eqlio",
        ["invitation.body"] = "{0} vous a invité à rejoindre Eqlio en tant que {1}. Choisissez un mot de passe pour créer votre compte.",
        ["invitation.open"] = "Créer votre compte",
        ["invitation.expires"] = "Le lien ne fonctionne qu'une fois, jusqu'au {0}. S'il a expiré, demandez-en un nouveau.",
        ["invitation.ignore"] = "Si vous n'attendiez pas cette invitation, vous pouvez ignorer ce message.",
        ["role.owner"] = "propriétaire",
        ["role.admin"] = "administrateur",
        ["role.member"] = "membre",
        ["role.viewer"] = "lecteur",
        ["subject.issueAssigned"] = "{0} : un problème vous a été attribué",
        ["subject.issueMentioned"] = "{0} : vous avez été mentionné dans un commentaire",
        ["issue.assigned.heading"] = "Un problème vous a été attribué",
        ["issue.assigned.body"] = "{0} vous a attribué ce problème du projet {1} :",
        ["issue.mentioned.heading"] = "Vous avez été mentionné dans un commentaire",
        ["issue.mentioned.body"] = "{0} vous a mentionné dans un commentaire sur ce problème du projet {1} :",
        ["issue.comment"] = "Le commentaire :",
        ["issue.someone"] = "Quelqu'un",
        ["issue.open"] = "Ouvrir le problème dans Eqlio",
        ["issue.openWithoutLink"] = "Ouvrez le problème dans Eqlio pour voir les détails.",
        ["issue.footer"] = "Vous recevez cet e-mail parce que les e-mails sur les problèmes sont activés dans votre compte Eqlio. Vous pouvez les désactiver dans les paramètres de notification de votre compte.",
    });
}
