namespace Eqlio.Api;

/// <summary>
/// Start-up checks for running more than one API copy (docs/install.md#kubernetes). Every copy must see the same
/// storage and key ring directories, and the migrations must be applied once rather than by each copy. The
/// settings come from the Helm chart: <c>Deployment:ApiReplicas</c> and <c>Deployment:SharedVolumes</c>.
/// </summary>
public static class DeploymentChecks
{
    public static IReadOnlyList<string> Warnings(IConfiguration configuration, string contentRoot)
    {
        var replicas = configuration.GetValue("Deployment:ApiReplicas", 1);
        if (replicas <= 1)
        {
            return [];
        }

        var warnings = new List<string>();
        if (!configuration.GetValue("Deployment:SharedVolumes", false))
        {
            warnings.Add(
                $"{replicas} API copies are configured, but the storage and key ring volumes are not marked as shared " +
                "(Deployment:SharedVolumes). Every copy must see the same storage, keys and site-keys directories " +
                "(a ReadWriteMany volume), or screenshots and reports go missing and secrets saved through one copy " +
                "cannot be read by another.");
        }

        if (configuration.GetValue("Database:MigrateOnStart", true))
        {
            warnings.Add(
                $"{replicas} API copies are configured and each migrates the database when it starts. Set " +
                "Database:MigrateOnStart to false and run the migrate command once per upgrade instead.");
        }

        foreach (var (setting, fallback) in new[] { ("Secrets:KeysPath", "keys"), ("Secrets:SiteKeysPath", "site-keys") })
        {
            var path = Path.GetFullPath(configuration[setting] is { Length: > 0 } configured ? configured : fallback, contentRoot);
            if (!Directory.Exists(path) || !Directory.EnumerateFiles(path, "key-*.xml").Any())
            {
                warnings.Add(
                    $"The key ring directory {path} ({setting}) holds no key yet. With {replicas} API copies, run the " +
                    "migrate command before they start, or each copy may make a key of its own and fail to read " +
                    "secrets another copy saved.");
            }
        }

        return warnings;
    }
}
