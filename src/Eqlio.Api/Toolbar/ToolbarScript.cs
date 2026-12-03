using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Eqlio.Api.Toolbar;

/// <summary>
/// The built visitor toolbar script, read once from <c>Toolbar:ScriptPath</c> (relative to the
/// content root). Its release combines the version in the file's banner with a short hash of the
/// file, so a changed file always gets a new address and a cached copy is never stale.
/// </summary>
public sealed partial class ToolbarScript
{
    public const string FileName = "eqlio-toolbar.js";
    public const string DefaultPath = "toolbar/" + FileName;

    private ToolbarScript(string path, byte[]? contents)
    {
        Path = path;
        Contents = contents;
        if (contents is null)
        {
            return;
        }

        var banner = BannerVersion().Match(Encoding.UTF8.GetString(contents, 0, Math.Min(contents.Length, 200)));
        Version = banner.Success ? banner.Groups[1].Value : "0.0.0";
        Release = $"{Version}-{Convert.ToHexStringLower(SHA256.HashData(contents))[..10]}";
        Integrity = "sha384-" + Convert.ToBase64String(SHA384.HashData(contents));
    }

    /// <summary>Where the file was looked for.</summary>
    public string Path { get; }

    /// <summary>The file's bytes; null when it is missing (for example when the toolbar was not built).</summary>
    public byte[]? Contents { get; }

    public bool Available => Contents is not null;

    /// <summary>The toolbar's version, for example <c>0.1.0</c>.</summary>
    public string? Version { get; }

    /// <summary>The version with a short hash of the file, for example <c>0.1.0-3f2a9c41d0</c>; part of the versioned address.</summary>
    public string? Release { get; }

    /// <summary>The Subresource Integrity value of the file.</summary>
    public string? Integrity { get; }

    /// <summary>The versioned address on this installation.</summary>
    public string? VersionedPath => Release is null ? null : $"/toolbar/{Release}/{FileName}";

    public static ToolbarScript Load(IConfiguration configuration, string contentRoot)
    {
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(contentRoot, configuration["Toolbar:ScriptPath"] ?? DefaultPath));
        return new ToolbarScript(path, File.Exists(path) ? File.ReadAllBytes(path) : null);
    }

    [GeneratedRegex(@"Eqlio visitor toolbar (\d+\.\d+\.\d+[0-9A-Za-z.\-]*)")]
    private static partial Regex BannerVersion();
}
