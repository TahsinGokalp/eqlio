using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Rules;

public static class RuleCatalogStore
{
    /// <summary>
    /// Stores <paramref name="catalog"/> unless its engine version is stored already, and returns the stored rules by
    /// rule id. Two workers storing the same version at once is fine: the second one reads the first one's rules.
    /// </summary>
    public static async Task<IReadOnlyDictionary<string, EngineRule>> EnsureAsync(
        EqlioDbContext db, RuleCatalog catalog, CancellationToken cancellationToken = default)
    {
        if (!await db.RuleCatalogs.AnyAsync(c => c.EngineVersion == catalog.EngineVersion, cancellationToken))
        {
            try
            {
                db.RuleCatalogs.Add(catalog);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Stored by another worker in the meantime.
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }

        return await db.EngineRules
            .AsNoTracking()
            .Where(rule => rule.EngineVersion == catalog.EngineVersion)
            .ToDictionaryAsync(rule => rule.RuleId, StringComparer.Ordinal, cancellationToken);
    }

    /// <summary>The engine version whose catalog was stored last, if any.</summary>
    public static Task<string?> LatestVersionAsync(EqlioDbContext db, CancellationToken cancellationToken = default) =>
        db.RuleCatalogs
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => c.EngineVersion)
            .FirstOrDefaultAsync(cancellationToken);
}
