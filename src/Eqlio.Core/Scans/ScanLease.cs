namespace Eqlio.Core.Scans;

/// <summary>
/// How a running scan shows it is alive. The worker running a scan renews <see cref="Scan.HeartbeatAt"/>; a scan
/// that has been running without a renewal for <see cref="StaleAfter"/> lost its worker and is resumed.
/// </summary>
public static class ScanLease
{
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(15);

    public static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(90);

    /// <summary>Starts and resumes after which a scan is given up as interrupted.</summary>
    public const int MaxAttempts = 5;
}
