using System.Text.Json;
using System.Text.Json.Nodes;

namespace Eqlio.Core.AuditLog;

/// <summary>
/// Builds the before and after summary of an audit log entry: the fields that differ between two versions of a
/// record, flattened to dotted paths, as two JSON objects. A field whose name suggests a secret is never written as
/// it is: a changed secret shows as <see cref="Masked"/> on both sides.
/// </summary>
public static class AuditChanges
{
    public const string Masked = "***";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    private static readonly string[] SecretWords = ["password", "secret", "token", "apikey", "cipher", "hash", "credential", "cookie", "privatekey"];

    /// <summary>Whether a field of this name may hold a secret.</summary>
    public static bool IsSecret(string name)
    {
        var lower = name.Replace("_", string.Empty).Replace("-", string.Empty).ToLowerInvariant();
        return SecretWords.Any(lower.Contains);
    }

    /// <summary>The changed fields of <paramref name="before"/> and <paramref name="after"/>; nulls when nothing changed.</summary>
    public static (string? Before, string? After) Compare(object? before, object? after)
    {
        var old = Flatten(before);
        var now = Flatten(after);
        var beforeObject = new JsonObject();
        var afterObject = new JsonObject();
        foreach (var key in old.Keys.Union(now.Keys).Order(StringComparer.Ordinal))
        {
            old.TryGetValue(key, out var a);
            now.TryGetValue(key, out var b);
            if (JsonNode.DeepEquals(a, b))
            {
                continue;
            }

            var secret = key.Split('.').Any(IsSecret);
            beforeObject[key] = secret ? (a is null ? null : Masked) : a?.DeepClone();
            afterObject[key] = secret ? (b is null ? null : Masked) : b?.DeepClone();
        }

        return afterObject.Count == 0 && beforeObject.Count == 0
            ? (null, null)
            : (Limit(beforeObject), Limit(afterObject));
    }

    /// <summary>The fields of one version of a record, for a record that was created or deleted.</summary>
    public static string? Snapshot(object? value)
    {
        var fields = Flatten(value);
        if (fields.Count == 0)
        {
            return null;
        }

        var result = new JsonObject();
        foreach (var (key, node) in fields.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            result[key] = key.Split('.').Any(IsSecret) ? (node is null ? null : Masked) : node?.DeepClone();
        }

        return Limit(result);
    }

    private static Dictionary<string, JsonNode?> Flatten(object? value)
    {
        var result = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        if (value is null)
        {
            return result;
        }

        var node = value as JsonNode ?? JsonSerializer.SerializeToNode(value, value.GetType(), Options);
        Walk(node, null, result);
        return result;
    }

    private static void Walk(JsonNode? node, string? path, Dictionary<string, JsonNode?> result)
    {
        if (node is JsonObject obj && (path is null || obj.Count > 0))
        {
            foreach (var (key, child) in obj)
            {
                Walk(child, path is null ? key : $"{path}.{key}", result);
            }
        }
        else if (path is not null)
        {
            result[path] = node;
        }
    }

    private static string Limit(JsonObject value)
    {
        var text = value.ToJsonString(Options);
        if (text.Length <= Accounts.SecurityEvent.ChangeMaxLength)
        {
            return text;
        }

        // Too long to keep whole: keep the names of the changed fields only.
        var names = new JsonObject { ["fields"] = new JsonArray([.. value.Select(pair => (JsonNode?)JsonValue.Create(pair.Key))]) };
        text = names.ToJsonString(Options);
        return text.Length <= Accounts.SecurityEvent.ChangeMaxLength ? text : """{"fields":"too many to list"}""";
    }
}
