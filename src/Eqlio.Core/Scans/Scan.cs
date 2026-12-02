using Eqlio.Core.Projects;

namespace Eqlio.Core.Scans;

public class Scan
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public required string Url { get; set; }

    public ScanStatus Status { get; set; } = ScanStatus.Pending;

    public string? PageTitle { get; set; }

    public string? Error { get; set; }

    public string? EngineVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public List<ScanIssue> Issues { get; set; } = [];
}
