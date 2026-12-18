using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Ai.Assistant;

/// <summary>Removes assistant conversations not used for longer than the installation keeps them.</summary>
public static class AssistantRetention
{
    /// <summary>The installation's assistant settings, or the defaults while none are saved.</summary>
    public static async Task<AssistantSettings> SettingsAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        (await db.OrganizationSettings.AsNoTracking().Select(s => s.Assistant).FirstOrDefaultAsync(cancellationToken)) ?? new AssistantSettings();

    /// <summary>The oldest last use a conversation may have and still be kept.</summary>
    public static DateTimeOffset Cutoff(AssistantSettings settings, DateTimeOffset now) =>
        now.AddDays(-Math.Clamp(settings.KeepDays, AssistantSettings.MinKeepDays, AssistantSettings.MaxKeepDays));

    /// <summary>Deletes the conversations past the retention period, with their messages, and returns how many went.</summary>
    public static async Task<int> PruneAsync(EqlioDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var cutoff = Cutoff(await SettingsAsync(db, cancellationToken), now);
        return await db.AssistantConversations.Where(c => c.UpdatedAt < cutoff).ExecuteDeleteAsync(cancellationToken);
    }
}
