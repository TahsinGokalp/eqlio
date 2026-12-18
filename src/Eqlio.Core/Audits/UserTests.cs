namespace Eqlio.Core.Audits;

/// <summary>The kind of assistive technology a test session was done with.</summary>
public enum AssistiveTechnologyKind
{
    /// <summary>No assistive technology: for example keyboard only or the browser's own zoom.</summary>
    None,

    ScreenReader,

    /// <summary>Screen magnification software.</summary>
    Magnifier,

    /// <summary>Voice control or speech recognition.</summary>
    VoiceControl,

    /// <summary>Switch access, including scanning and single-switch input.</summary>
    SwitchAccess,

    Other,
}

/// <summary>
/// A general disability category of a participant in a test with users with disabilities. Only these broad categories
/// are kept, never a diagnosis; the category is health data and is stored only with the participant's explicit consent.
/// </summary>
public enum DisabilityCategory
{
    Vision,

    Hearing,

    /// <summary>Physical or motor.</summary>
    Mobility,

    Cognitive,

    Speech,

    /// <summary>More than one of the others.</summary>
    Multiple,
}

/// <summary>How a tester got on with one task.</summary>
public enum TestTaskOutcome
{
    Completed,

    /// <summary>Completed with difficulty, help or a workaround.</summary>
    Struggled,

    NotCompleted,
}

/// <summary>
/// One session of testing an audit's subject with assistive technology, by an expert or by a person with a disability:
/// who tested (a pseudonym or a role, not necessarily a name), with which assistive technology, browser, operating
/// system and device, the tasks tried and how each went, observations and evidence files. Works for every standard.
/// </summary>
public class AuditTestSession
{
    public const int TesterMaxLength = 100;
    public const int TextMaxLength = 200;
    public const int ObservationsMaxLength = 4000;
    public const int MaxPerAudit = 200;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>A pseudonym or role, such as "Tester A" or "screen reader user"; a real name is not needed.</summary>
    public required string Tester { get; set; }

    /// <summary>Whether the tester is a participant with a disability, rather than an expert using assistive technology.</summary>
    public bool Participant { get; set; }

    /// <summary>
    /// The participant's general disability category; kept only while <see cref="Consent"/> is given. Health data.
    /// </summary>
    public DisabilityCategory? DisabilityCategory { get; set; }

    /// <summary>Whether the participant gave explicit consent to recording their disability category.</summary>
    public bool Consent { get; set; }

    public AssistiveTechnologyKind AssistiveTechnology { get; set; }

    /// <summary>The product, such as NVDA, JAWS, VoiceOver, TalkBack, ZoomText or Dragon.</summary>
    public string? AssistiveTechnologyName { get; set; }

    public string? AssistiveTechnologyVersion { get; set; }

    /// <summary>The browser and its version, such as "Firefox 133".</summary>
    public string? Browser { get; set; }

    /// <summary>The operating system and its version, such as "Windows 11".</summary>
    public string? OperatingSystem { get; set; }

    /// <summary>The device, such as "laptop" or "iPhone 15".</summary>
    public string? Device { get; set; }

    /// <summary>General observations of the session.</summary>
    public string? Observations { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<AuditTestTask> Tasks { get; set; } = [];

    public List<AuditTestFile> Files { get; set; } = [];
}

/// <summary>A task tried in a test session, such as signing in, with how it went and what was seen.</summary>
public class AuditTestTask
{
    public const int TitleMaxLength = 200;
    public const int ObservationMaxLength = 4000;
    public const int MaxPerSession = 30;

    public long Id { get; set; }

    public long SessionId { get; set; }

    public int Position { get; set; }

    public required string Title { get; set; }

    /// <summary>How it went; empty while it has not been tried yet.</summary>
    public TestTaskOutcome? Outcome { get; set; }

    public string? Observation { get; set; }
}

/// <summary>An evidence file of a test session: an image, such as a screenshot or a photo of the set-up.</summary>
public class AuditTestFile
{
    public const int MaxPerSession = 20;

    public long Id { get; set; }

    public long SessionId { get; set; }

    /// <summary>The uploaded file's name, without a path.</summary>
    public required string Name { get; set; }

    /// <summary>The file's path relative to the storage directory.</summary>
    public required string FilePath { get; set; }

    public required string ContentType { get; set; }

    public long FileSize { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
