using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.AuditLog;

/// <summary>Removes audit log entries older than the retention period; the only way entries are ever deleted.</summary>
public static class AuditLogRetention
{
    /// <summary>Deletes the entries older than the audit log's retention period and returns how many went.</summary>
    public static async Task<int> PruneAsync(EqlioDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var settings = await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var days = Math.Clamp(settings?.AuditLog.KeepDays ?? AuditLogSettings.DefaultKeepDays, AuditLogSettings.MinKeepDays, AuditLogSettings.MaxKeepDays);
        var cutoff = now.AddDays(-days);
        return await db.SecurityEvents.Where(e => e.At < cutoff).ExecuteDeleteAsync(cancellationToken);
    }
}
