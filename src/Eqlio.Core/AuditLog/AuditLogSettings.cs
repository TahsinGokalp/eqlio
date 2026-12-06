namespace Eqlio.Core.AuditLog;

/// <summary>How the audit log keeps its entries (see <c>docs/audit-log.md</c>).</summary>
public class AuditLogSettings
{
    public const int DefaultKeepDays = 365;
    public const int MinKeepDays = 30;
    public const int MaxKeepDays = 3650;

    /// <summary>Entries older than this many days are removed by the nightly clean-up.</summary>
    public int KeepDays { get; set; } = DefaultKeepDays;

    /// <summary>Whether entries keep the client's IP address, which is personal data.</summary>
    public bool StoreIpAddresses { get; set; } = true;

    public AuditLogSettings Copy() => new() { KeepDays = KeepDays, StoreIpAddresses = StoreIpAddresses };
}
