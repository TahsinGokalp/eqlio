using Eqlio.Core.Scans;

namespace Eqlio.Core.Projects;

/// <summary>A website that is scanned. Every scan belongs to one project.</summary>
public class Project
{
    public const int NameMaxLength = 100;

    /// <summary>The database's unique index on the lowered name: names are unique regardless of case.</summary>
    public const string NameIndex = "IX_Projects_Name_Lower";

    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>The site's home address; scans start here and stay on its host.</summary>
    public required string BaseUrl { get; set; }

    /// <summary>Language for reports and explanations of this project (an interface language code).</summary>
    public required string DefaultLanguage { get; set; }

    public ScanSettings Settings { get; set; } = new();

    /// <summary>The visitor toolbar's settings; null until they are first saved, which means the defaults.</summary>
    public ToolbarSettings? Toolbar { get; set; }

    /// <summary>When the site is scanned on its own; null when it is not (see <see cref="ScheduledScans"/>).</summary>
    public ScanSchedule? Schedule { get; set; }

    /// <summary>When the schedule last came due, whether or not a scan was started then.</summary>
    public DateTimeOffset? ScheduleLastRunAt { get; set; }

    /// <summary>What happened when the schedule last came due.</summary>
    public ScheduledRunOutcome? ScheduleLastOutcome { get; set; }

    /// <summary>The scan the schedule last started, or the scan still running that it waited for.</summary>
    public Guid? ScheduleLastScanId { get; set; }

    /// <summary>Who is told about scans by e-mail, and when; null until first saved, which sends no e-mail.</summary>
    public Alerts.ProjectAlerts? Alerts { get; set; }

    /// <summary>The sign-in details scans send to the site, encrypted; null when the site is scanned signed out.</summary>
    public SiteAuthentication? Authentication { get; set; }

    /// <summary>The project's own retention rule; empty to follow the installation's.</summary>
    public Retention.RetentionSettings? Retention { get; set; }

    /// <summary>The team the project belongs to; null for a general project, which everyone sees.</summary>
    public Guid? TeamId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<Scan> Scans { get; set; } = [];
}
