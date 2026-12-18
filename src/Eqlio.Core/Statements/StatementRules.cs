using System.Net.Mail;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Audits.Turkey;

namespace Eqlio.Core.Statements;

/// <summary>
/// How a statement is drafted from an audit and checked (see <c>docs/statements.md</c>): the compliance status the
/// audit suggests, the content it lists as not accessible, and what a statement must have before its files are built.
/// </summary>
public static class StatementRules
{
    /// <summary>The Schlichtungsstelle of § 16 BGG, linked from a German statement as § 12b (2) 3 BGG asks.</summary>
    public const string GermanConciliationBody = "Schlichtungsstelle nach dem Behindertengleichstellungsgesetz (BGG)";

    public const string GermanConciliationUrl = "https://www.schlichtungsstelle-bgg.de/";

    /// <summary>The law a French statement refers to, as the RGAA's model words it after "conformément à".</summary>
    public const string FrenchLegislation = "l'article 47 de la loi n° 2005-102 du 11 février 2005";

    /// <summary>The tools Eqlio itself brings to an audit, written into a French statement's draft.</summary>
    public const string FrenchTools = "Eqlio (analyse automatique avec le moteur de règles axe-core, grille d'audit RGAA)";

    /// <summary>The languages a template is written in; the first is the default.</summary>
    public static IReadOnlyList<string> Languages(StatementTemplate template) => template switch
    {
        StatementTemplate.Germany => ["de"],
        StatementTemplate.UnitedKingdom => ["en"],
        StatementTemplate.France => ["fr"],
        _ => ["en", "tr", "de", "es", "it", "nl", "pt", "pl"],
    };

    /// <summary>
    /// The status the audit's results point to. Failures make it partially compliant, or not compliant when most of
    /// the applicable criteria failed. Full compliance is suggested only when every criterion is passed or not
    /// applicable, and even then a person has to choose it. Nothing is suggested while criteria are not evaluated and
    /// none failed: the audit has not shown enough.
    /// </summary>
    public static ComplianceStatus? Suggest(AuditTableSummary summary)
    {
        if (summary.Failed > 0)
        {
            var applicable = summary.Total - summary.NotApplicable;
            return summary.Failed * 2 > applicable ? ComplianceStatus.NotCompliant : ComplianceStatus.Partial;
        }

        return summary.NotEvaluated == 0 && summary.Total > 0 ? ComplianceStatus.Full : null;
    }

    /// <summary>Whether declaring full compliance needs a person's explicit confirmation: some criterion failed or is not evaluated.</summary>
    public static bool FullNeedsConfirmation(AuditTableSummary summary) => summary.Failed > 0 || summary.NotEvaluated > 0;

    /// <summary>
    /// The status the RGAA's rule gives for an audit's rates: totally compliant when every applicable criterion is met,
    /// partially when at least 50 % are, not compliant below 50 % or while the audit has no rate. As for the other
    /// templates, full compliance is suggested but a person has to choose it.
    /// </summary>
    public static ComplianceStatus SuggestRgaa(RgaaRates rates) =>
        rates.Percentage is not { } percentage ? ComplianceStatus.NotCompliant
        : rates.NonConforming == 0 ? ComplianceStatus.Full
        : percentage >= 50 ? ComplianceStatus.Partial
        : ComplianceStatus.NotCompliant;

    /// <summary>Whether a template is drafted from an audit's standard: the French one only from an audit under the RGAA.</summary>
    public static bool Fits(StatementTemplate template, AuditStandard standard) =>
        template == StatementTemplate.France ? standard == AuditStandard.Rgaa : standard != AuditStandard.Rgaa;

    /// <summary>Whether a template and basis declare a compliance status; the German service information does not.</summary>
    public static bool HasStatus(StatementTemplate template, GermanBasis? basis) =>
        !(template == StatementTemplate.Germany && basis == GermanBasis.Bfsg);

    /// <summary>A new draft from a completed audit's table, in the statement's language.</summary>
    public static StatementContent Draft(
        AuditTable table, Audit audit, StatementTemplate template, string language, GermanBasis? basis, DateOnly today)
    {
        basis = template == StatementTemplate.Germany ? basis ?? GermanBasis.Bitv : null;
        if (template == StatementTemplate.France)
        {
            return DraftFrance(table, audit, today);
        }

        var suggested = HasStatus(template, basis) ? Suggest(table.Summary) : null;
        var bitv = basis == GermanBasis.Bitv;
        return new StatementContent
        {
            Basis = basis,
            SiteName = table.ProjectName,
            Organisation = audit.Institution,
            Scope = table.SiteUrl,
            Legislation = bitv
                ? "dem Behindertengleichstellungsgesetz (BGG) und der Barrierefreie-Informationstechnik-Verordnung (BITV 2.0)"
                : null,
            Standard = template == StatementTemplate.UnitedKingdom ? null : StandardName(language, table.WcagVersion, table.WcagLevel),
            // A person chooses full compliance; the audit only points to it.
            Status = suggested == ComplianceStatus.Full ? null : suggested,
            NonCompliances =
            [
                .. table.Criteria
                    .Where(c => c.Status == CriterionStatus.Failed)
                    .Select(c => new StatementItem(c.Number, string.IsNullOrWhiteSpace(c.Note) ? c.Name : $"{c.Name}: {c.Note.Trim()}"))
                    .Take(StatementContent.MaxItems),
            ],
            PreparedOn = today,
            Method = EvaluationMethod.SelfAssessment,
            EnforcementBody = bitv ? GermanConciliationBody : null,
            EnforcementUrl = bitv ? GermanConciliationUrl : null,
        };
    }

    /// <summary>
    /// The French draft: the RGAA and the law it applies, the status the rates point to (full compliance left to a
    /// person), the failed criteria with their number and the auditor's note, and Eqlio among the tools.
    /// </summary>
    private static StatementContent DraftFrance(AuditTable table, Audit audit, DateOnly today)
    {
        var suggested = table.Rgaa is { } rates ? SuggestRgaa(rates) : ComplianceStatus.NotCompliant;
        return new StatementContent
        {
            SiteName = table.ProjectName,
            Organisation = audit.Institution,
            Scope = table.SiteUrl,
            Legislation = FrenchLegislation,
            Standard = $"le référentiel général d'amélioration de l'accessibilité (RGAA), version {table.StandardVersion ?? Rgaa.Version}",
            Status = suggested == ComplianceStatus.Full ? null : suggested,
            NonCompliances =
            [
                .. table.Criteria
                    .Where(c => table.Rgaa?.Statuses.GetValueOrDefault(c.Number) == RgaaStatus.NonConforming)
                    .Select(c => new StatementItem(
                        c.Number,
                        Rgaa.Find(c.Number) is { } criterion
                            ? $"Critère {criterion.Number} : {criterion.Title}" + (string.IsNullOrWhiteSpace(c.Note) ? string.Empty : $" {c.Note.Trim()}")
                            : c.Name))
                    .Take(StatementContent.MaxItems),
            ],
            PreparedOn = today,
            Method = EvaluationMethod.SelfAssessment,
            Tools = FrenchTools,
        };
    }

    /// <summary>
    /// The name of the audit's WCAG version and level, in the statement's language, as it reads after "compliant with"
    /// (in German in the dative, after "mit"; in Polish in the instrumental, after "z"; in Italian with the preposition "a" joined to the article, after "conforme").
    /// </summary>
    public static string StandardName(string language, string version, string level) => language switch
    {
        "tr" => $"Web İçeriği Erişilebilirlik Yönergeleri (WCAG) {version}, {level} düzeyi",
        "de" => $"den Web Content Accessibility Guidelines (WCAG) {version}, Konformitätsstufe {level}",
        "es" => $"las Pautas de Accesibilidad para el Contenido Web (WCAG) {version}, nivel {level}",
        "it" => $"alle Linee guida per l'accessibilità dei contenuti Web (WCAG) {version}, livello {level}",
        "pl" => $"Wytycznymi dotyczącymi dostępności treści internetowych (WCAG) {version} na poziomie {level}",
        "pt" => $"as Diretrizes de Acessibilidade para Conteúdo Web (WCAG) {version}, nível {level}",
        "nl" => $"de Richtlijnen voor Toegankelijkheid van Webcontent (WCAG) {version}, niveau {level}",
        _ => $"the Web Content Accessibility Guidelines (WCAG) {version}, Level {level}",
    };

    /// <summary>
    /// What the statement still needs before its files can be built, as field names: the mandatory content of its
    /// template that only a person can give.
    /// </summary>
    public static IReadOnlyList<string> Missing(StatementTemplate template, StatementContent content)
    {
        var missing = new List<string>();
        var bfsg = template == StatementTemplate.Germany && content.Basis == GermanBasis.Bfsg;
        if (Empty(content.Organisation))
        {
            missing.Add("organisation");
        }

        if (Empty(content.Scope))
        {
            missing.Add("scope");
        }

        if (template is StatementTemplate.UnitedKingdom or StatementTemplate.France && Empty(content.SiteName))
        {
            missing.Add("siteName");
        }

        if (template != StatementTemplate.UnitedKingdom && !bfsg && Empty(content.Legislation))
        {
            missing.Add("legislation");
        }

        if (template != StatementTemplate.UnitedKingdom && Empty(content.Standard))
        {
            missing.Add("standard");
        }

        if (!bfsg && content.Status is null)
        {
            missing.Add("status");
        }

        // A statement that is not fully compliant names what is not accessible and why.
        if (!bfsg && content.Status is ComplianceStatus.Partial or ComplianceStatus.NotCompliant &&
            content.NonCompliances.Count == 0 && Empty(content.DisproportionateBurden) && Empty(content.OutOfScope))
        {
            missing.Add("nonAccessibleContent");
        }

        if (content.PreparedOn is null)
        {
            missing.Add("preparedOn");
        }

        if (!bfsg && Empty(content.FeedbackUrl) && Empty(content.ContactEmail) && Empty(content.ContactPhone))
        {
            missing.Add("feedback");
        }

        if (bfsg)
        {
            if (Empty(content.ServiceDescription))
            {
                missing.Add("serviceDescription");
            }

            if (Empty(content.ServiceDelivery))
            {
                missing.Add("serviceDelivery");
            }
        }

        if (template == StatementTemplate.France)
        {
            // The RGAA's format links the multi-year plan and names the technologies and the test environment.
            if (Empty(content.MultiYearPlanUrl))
            {
                missing.Add("multiYearPlanUrl");
            }

            if (Empty(content.Technologies))
            {
                missing.Add("technologies");
            }

            if (Empty(content.TestEnvironment))
            {
                missing.Add("testEnvironment");
            }

            // The recourse to the Défenseur des droits is fixed wording.
            return missing;
        }

        // The United Kingdom's enforcement wording is fixed; the others name a body to turn to.
        if (template != StatementTemplate.UnitedKingdom && Empty(content.EnforcementBody))
        {
            missing.Add("enforcementBody");
        }

        if (template != StatementTemplate.UnitedKingdom && !bfsg && Empty(content.EnforcementUrl))
        {
            missing.Add("enforcementUrl");
        }

        return missing;
    }

    /// <summary>
    /// Checks the content a person sent and returns it tidied (trimmed, empty text as null), or the errors by field.
    /// </summary>
    /// <param name="criteria">The criteria of the audit's standard, which a non-accessible item may name.</param>
    public static bool TryValidate(
        StatementTemplate template,
        StatementContent? content,
        IReadOnlySet<string> criteria,
        out StatementContent tidy,
        out Dictionary<string, string[]> errors)
    {
        errors = [];
        content ??= new StatementContent();
        var found = errors;

        string? Short(string field, string? value, int max = StatementContent.ShortMaxLength)
        {
            var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (trimmed?.Length > max)
            {
                found[field] = [$"Use at most {max} characters."];
            }

            return trimmed;
        }

        string? Url(string field, string? value)
        {
            var trimmed = Short(field, value, StatementContent.UrlMaxLength);
            if (trimmed is not null && !found.ContainsKey(field) &&
                !(Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            {
                found[field] = ["Enter an address that starts with https:// or http://."];
            }

            return trimmed;
        }

        GermanBasis? basis = null;
        if (template == StatementTemplate.Germany)
        {
            basis = content.Basis ?? GermanBasis.Bitv;
            if (!Enum.IsDefined(basis.Value))
            {
                errors["basis"] = ["Choose bitv or bfsg."];
            }
        }

        if (content.Status is { } status && !Enum.IsDefined(status))
        {
            errors["status"] = ["Choose full, partial or notCompliant."];
        }
        else if (content.Status is not null && !HasStatus(template, basis))
        {
            errors["status"] = ["The information under the BFSG has no compliance status."];
        }

        if (!Enum.IsDefined(content.Method))
        {
            errors["method"] = ["Choose selfAssessment or thirdParty."];
        }

        var items = new List<StatementItem>();
        var given = content.NonCompliances ?? [];
        if (given.Count > StatementContent.MaxItems)
        {
            errors["nonCompliances"] = [$"List at most {StatementContent.MaxItems} items."];
        }
        else
        {
            foreach (var item in given)
            {
                var text = string.IsNullOrWhiteSpace(item?.Text) ? null : item.Text.Trim();
                var criterion = string.IsNullOrWhiteSpace(item?.Criterion) ? null : item.Criterion.Trim();
                if (text is null || text.Length > StatementContent.ItemMaxLength)
                {
                    errors["nonCompliances"] = [$"Describe each item in 1 to {StatementContent.ItemMaxLength} characters."];
                    break;
                }

                if (criterion is not null && !criteria.Contains(criterion))
                {
                    errors["nonCompliances"] = [$"{criterion} is not a success criterion of the audit."];
                    break;
                }

                items.Add(new StatementItem(criterion, text));
            }
        }

        var email = Short("contactEmail", content.ContactEmail);
        if (email is not null && !errors.ContainsKey("contactEmail") && !(MailAddress.TryCreate(email, out var parsed) && parsed.Address == email))
        {
            errors["contactEmail"] = ["Enter an e-mail address."];
        }

        tidy = new StatementContent
        {
            Basis = basis,
            SiteName = Short("siteName", content.SiteName),
            Organisation = Short("organisation", content.Organisation),
            Scope = Short("scope", content.Scope, StatementContent.TextMaxLength),
            Legislation = Short("legislation", content.Legislation),
            Standard = Short("standard", content.Standard),
            Status = content.Status,
            NonCompliances = items,
            DisproportionateBurden = Short("disproportionateBurden", content.DisproportionateBurden, StatementContent.TextMaxLength),
            OutOfScope = Short("outOfScope", content.OutOfScope, StatementContent.TextMaxLength),
            Alternatives = Short("alternatives", content.Alternatives, StatementContent.TextMaxLength),
            PreparedOn = content.PreparedOn,
            Method = content.Method,
            MethodNote = Short("methodNote", content.MethodNote, StatementContent.TextMaxLength),
            LastReviewedOn = content.LastReviewedOn,
            FeedbackUrl = Url("feedbackUrl", content.FeedbackUrl),
            ContactEmail = email,
            ContactPhone = Short("contactPhone", content.ContactPhone),
            ContactDetails = Short("contactDetails", content.ContactDetails, StatementContent.TextMaxLength),
            EnforcementBody = Short("enforcementBody", content.EnforcementBody),
            EnforcementUrl = Url("enforcementUrl", content.EnforcementUrl),
            EnforcementContact = Short("enforcementContact", content.EnforcementContact, StatementContent.TextMaxLength),
            NorthernIreland = template == StatementTemplate.UnitedKingdom && content.NorthernIreland,
            ServiceDescription = Short("serviceDescription", content.ServiceDescription, StatementContent.TextMaxLength),
            ServiceDelivery = Short("serviceDelivery", content.ServiceDelivery, StatementContent.TextMaxLength),
            Improvements = Short("improvements", content.Improvements, StatementContent.TextMaxLength),
            ReportUrl = Url("reportUrl", content.ReportUrl),
            MultiYearPlanUrl = template == StatementTemplate.France ? Url("multiYearPlanUrl", content.MultiYearPlanUrl) : null,
            ActionPlanUrl = template == StatementTemplate.France ? Url("actionPlanUrl", content.ActionPlanUrl) : null,
            Technologies = template == StatementTemplate.France ? Short("technologies", content.Technologies, StatementContent.TextMaxLength) : null,
            TestEnvironment = template == StatementTemplate.France ? Short("testEnvironment", content.TestEnvironment, StatementContent.TextMaxLength) : null,
            Tools = template == StatementTemplate.France ? Short("tools", content.Tools, StatementContent.TextMaxLength) : null,
        };
        return errors.Count == 0;
    }

    /// <summary>Whether the audit is of a mobile application; a statement then speaks of the application.</summary>
    public static bool Mobile(Audit audit) => audit.Platform == AuditPlatform.Mobile;

    private static bool Empty(string? value) => string.IsNullOrWhiteSpace(value);
}
