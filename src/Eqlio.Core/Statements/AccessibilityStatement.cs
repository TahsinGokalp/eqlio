namespace Eqlio.Core.Statements;

/// <summary>Which model an accessibility statement follows, and so which sections it has (see <c>docs/statements.md</c>).</summary>
public enum StatementTemplate
{
    /// <summary>The EU model statement of Commission Implementing Decision (EU) 2018/1523; English, Turkish or German.</summary>
    Eu,

    /// <summary>Germany: the statement of § 12b BGG and § 7 BITV 2.0, or the information of § 14 and annex 3 BFSG; German only.</summary>
    Germany,

    /// <summary>The United Kingdom government's sample statement; English only.</summary>
    UnitedKingdom,

    /// <summary>
    /// France: the déclaration d'accessibilité in the format the RGAA sets, drafted from an audit under the RGAA; French
    /// only.
    /// </summary>
    France,
}

/// <summary>The German law a German statement follows.</summary>
public enum GermanBasis
{
    /// <summary>Public bodies of the federation: § 12b BGG and § 7 BITV 2.0.</summary>
    Bitv,

    /// <summary>Service providers: § 14 and annex 3 of the BFSG.</summary>
    Bfsg,
}

/// <summary>The compliance status the statement declares; the three options of the EU model.</summary>
public enum ComplianceStatus
{
    /// <summary>All requirements are met without exceptions.</summary>
    Full,

    /// <summary>Most requirements are met, with some exceptions.</summary>
    Partial,

    /// <summary>Most requirements are not met.</summary>
    NotCompliant,
}

/// <summary>How the declarations were assessed (article 3(1) of Decision 2018/1523, § 7(5) BITV 2.0).</summary>
public enum EvaluationMethod
{
    SelfAssessment,
    ThirdParty,
}

/// <summary>
/// An accessibility statement drafted from a completed audit. The draft is filled in from the audit and by a person;
/// the organisation publishing it is responsible for what it says. Its files are built by the worker as audit reports
/// of kind <c>Statement</c>.
/// </summary>
public class AccessibilityStatement
{
    public const int MaxPerAudit = 20;

    public Guid Id { get; set; }

    public Guid AuditId { get; set; }

    public StatementTemplate Template { get; set; }

    /// <summary>The language the statement is written in; fixed by the template for Germany and the United Kingdom.</summary>
    public required string Language { get; set; }

    public StatementContent Content { get; set; } = new();

    /// <summary>
    /// When a person confirmed a full compliance status although the audit has criteria failed or not evaluated;
    /// cleared when the status changes.
    /// </summary>
    public DateTimeOffset? FullConfirmedAt { get; set; }

    public Guid? FullConfirmedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}

/// <summary>A piece of content that is not accessible, with the success criterion it fails when there is one.</summary>
public sealed record StatementItem(string? Criterion, string Text);

/// <summary>What a statement says, as entered; stored as JSON.</summary>
public sealed record StatementContent
{
    public const int ShortMaxLength = 300;
    public const int TextMaxLength = 4000;
    public const int ItemMaxLength = 1000;
    public const int UrlMaxLength = 2000;
    public const int MaxItems = 200;

    /// <summary>For the German template: the law it follows.</summary>
    public GermanBasis? Basis { get; init; }

    /// <summary>The website's or application's name, used in the heading of the United Kingdom statement.</summary>
    public string? SiteName { get; init; }

    /// <summary>The public sector body or service provider the statement is for.</summary>
    public string? Organisation { get; init; }

    /// <summary>The websites or mobile applications it applies to; for an application, with its version and date.</summary>
    public string? Scope { get; init; }

    /// <summary>The national legislation the statement refers to (EU model and Germany).</summary>
    public string? Legislation { get; init; }

    /// <summary>The standard or technical specification compliance is declared with (EU model and Germany).</summary>
    public string? Standard { get; init; }

    public ComplianceStatus? Status { get; init; }

    /// <summary>Content that fails the requirements, in plain words.</summary>
    public List<StatementItem> NonCompliances { get; init; } = [];

    /// <summary>Content for which a disproportionate burden is claimed, and why.</summary>
    public string? DisproportionateBurden { get; init; }

    /// <summary>Content outside the scope of the legislation.</summary>
    public string? OutOfScope { get; init; }

    /// <summary>Accessible alternatives to the content above.</summary>
    public string? Alternatives { get; init; }

    public DateOnly? PreparedOn { get; init; }

    public EvaluationMethod Method { get; init; } = EvaluationMethod.SelfAssessment;

    /// <summary>Who assessed and how, beyond what Eqlio writes from the audit.</summary>
    public string? MethodNote { get; init; }

    public DateOnly? LastReviewedOn { get; init; }

    /// <summary>The feedback mechanism: a form or page to report barriers.</summary>
    public string? FeedbackUrl { get; init; }

    public string? ContactEmail { get; init; }

    public string? ContactPhone { get; init; }

    /// <summary>Who handles the feedback, and other ways to reach them.</summary>
    public string? ContactDetails { get; init; }

    /// <summary>The enforcement body; for the German service information, the market surveillance authority.</summary>
    public string? EnforcementBody { get; init; }

    public string? EnforcementUrl { get; init; }

    public string? EnforcementContact { get; init; }

    /// <summary>For the United Kingdom: an organisation in Northern Ireland refers complaints to the ECNI.</summary>
    public bool NorthernIreland { get; init; }

    /// <summary>BFSG annex 3 1(a): a general description of the service.</summary>
    public string? ServiceDescription { get; init; }

    /// <summary>BFSG annex 3 1(b): what is needed to understand how the service is carried out.</summary>
    public string? ServiceDelivery { get; init; }

    /// <summary>Measures planned or taken to improve accessibility (optional content).</summary>
    public string? Improvements { get; init; }

    /// <summary>A link to the evaluation report (optional content).</summary>
    public string? ReportUrl { get; init; }

    /// <summary>For France: the multi-year accessibility plan (schéma pluriannuel).</summary>
    public string? MultiYearPlanUrl { get; init; }

    /// <summary>For France: the action plan of the current year, with the review of the previous year's actions.</summary>
    public string? ActionPlanUrl { get; init; }

    /// <summary>For France: the technologies the site or application is built with.</summary>
    public string? Technologies { get; init; }

    /// <summary>For France: the user agents and assistive technologies the audit was done with.</summary>
    public string? TestEnvironment { get; init; }

    /// <summary>For France: the tools used during the evaluation.</summary>
    public string? Tools { get; init; }
}
