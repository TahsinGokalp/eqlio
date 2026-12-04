using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Rules;

public static class RuleCatalogStore
{
    /// <summary>
    /// Stores <paramref name="catalog"/> unless its engine version is stored already, and returns the stored rules by
    /// rule id. Two workers storing the same version at once is fine: the second one reads the first one's rules. Rules
    /// missing from a stored version, such as Eqlio's own rules added in a later release, are added to it.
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

        var stored = await ReadAsync(db, catalog.EngineVersion, cancellationToken);

        // Eqlio's own rules (KeyboardRules) can be added after an engine version's catalog was first stored.
        var missing = catalog.Rules.Where(rule => !stored.ContainsKey(rule.RuleId)).ToList();
        if (missing.Count == 0)
        {
            return stored;
        }

        try
        {
            db.EngineRules.AddRange(missing.Select(rule => new EngineRule
            {
                EngineVersion = catalog.EngineVersion,
                RuleId = rule.RuleId,
                Impact = rule.Impact,
                BestPractice = rule.BestPractice,
                EnabledByDefault = rule.EnabledByDefault,
                Experimental = rule.Experimental,
                Deprecated = rule.Deprecated,
                Help = rule.Help,
                Description = rule.Description,
                HelpUrl = rule.HelpUrl,
                Tags = [.. rule.Tags],
                Criteria = [.. rule.Criteria],
            }));
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Added by another worker in the meantime.
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        return await ReadAsync(db, catalog.EngineVersion, cancellationToken);
    }

    private static Task<Dictionary<string, EngineRule>> ReadAsync(
        EqlioDbContext db, string engineVersion, CancellationToken cancellationToken) =>
        db.EngineRules
            .AsNoTracking()
            .Where(rule => rule.EngineVersion == engineVersion)
            .ToDictionaryAsync(rule => rule.RuleId, StringComparer.Ordinal, cancellationToken);

    /// <summary>The engine version whose catalog was stored last, if any.</summary>
    public static Task<string?> LatestVersionAsync(EqlioDbContext db, CancellationToken cancellationToken = default) =>
        db.RuleCatalogs
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => c.EngineVersion)
            .FirstOrDefaultAsync(cancellationToken);
}
