using Microsoft.Extensions.Configuration;

namespace Eqlio.Core.Evidence;

/// <summary>
/// Screenshot files on disk, under <c>Storage:Path</c> (default <c>storage</c> next to the application). The
/// database keeps only paths relative to this root: <c>scans/{scan}/{page}/{name}.webp</c>.
/// </summary>
/// <remarks>The API and the worker share the directory (a Docker volume), so both must point at the same place.</remarks>
public sealed class EvidenceStore
{
    public const string ContentType = "image/webp";

    private const string ScansDirectory = "scans";

    private const string AuditsDirectory = "audits";

    private const string SignLanguageDirectory = "sign-language";

    private const string AudioVersionsDirectory = "audio-versions";

    public EvidenceStore(string root)
    {
        Root = Path.GetFullPath(root);
    }

    /// <summary>The absolute storage directory.</summary>
    public string Root { get; }

    /// <param name="contentRoot">The directory a relative <c>Storage:Path</c> is resolved against.</param>
    public static EvidenceStore FromConfiguration(IConfiguration configuration, string contentRoot) =>
        new(Path.Combine(contentRoot, configuration["Storage:Path"] is { Length: > 0 } path ? path : "storage"));

    /// <summary>The relative path of a screenshot of one page of a scan.</summary>
    public static string PathFor(Guid scanId, long pageId, string name) =>
        $"{ScansDirectory}/{scanId:N}/{pageId}/{name}.webp";

    /// <summary>The relative path of the screenshot taken when step <paramref name="position"/> of a scan's flows failed.</summary>
    public static string FlowPathFor(Guid scanId, int position) =>
        $"{ScansDirectory}/{scanId:N}/flow/{position}.webp";

    /// <summary>The relative path of a file of a scan report; it is kept with the scan's other files.</summary>
    public static string ReportPathFor(Guid scanId, Guid reportId, string extension) =>
        $"{ScansDirectory}/{scanId:N}/reports/{reportId:N}.{extension}";

    /// <summary>The relative path of an image taken for an alternative-text suggestion; it is kept with the scan's other files.</summary>
    public static string AltTextPathFor(Guid scanId, Guid suggestionId) =>
        $"{ScansDirectory}/{scanId:N}/alt-text/{suggestionId:N}.jpg";

    /// <summary>The relative path of an image taken for an AI review of a page; it is kept with the scan's other files.</summary>
    public static string AiReviewPathFor(Guid scanId, Guid runId, long pageId, int number) =>
        $"{ScansDirectory}/{scanId:N}/ai-review/{runId:N}/{pageId}-{number}.jpg";

    /// <summary>The relative path of a file uploaded as evidence of an audit result.</summary>
    public static string AuditPathFor(Guid auditId, Guid fileId, string extension) =>
        $"{AuditsDirectory}/{auditId:N}/{fileId:N}.{extension}";

    /// <summary>The relative path of a file of a sign-language video: the uploaded file or a smaller copy of it.</summary>
    public static string SignLanguagePathFor(Guid projectId, Guid videoId, string name) =>
        $"{SignLanguageDirectory}/{projectId:N}/{videoId:N}/{name}";

    /// <summary>Removes the files of one sign-language video.</summary>
    public void DeleteSignLanguageVideo(Guid projectId, Guid videoId) =>
        DeleteDirectory(Path.Combine(Root, SignLanguageDirectory, projectId.ToString("N"), videoId.ToString("N")));

    /// <summary>Removes the files of every sign-language video of a project.</summary>
    public void DeleteSignLanguageProject(Guid projectId) =>
        DeleteDirectory(Path.Combine(Root, SignLanguageDirectory, projectId.ToString("N")));

    /// <summary>The sign-language video files of a project and their bytes.</summary>
    public FileUsage SignLanguageUsage(Guid projectId) => Usage(Path.Combine(Root, SignLanguageDirectory, projectId.ToString("N")));

    /// <summary>The relative path of an audio version's sound file for one reading unit.</summary>
    public static string AudioVersionPathFor(Guid projectId, Guid versionId, int unit, string extension) =>
        $"{AudioVersionsDirectory}/{projectId:N}/{versionId:N}/{unit}.{extension}";

    /// <summary>Removes the sound files of one audio version.</summary>
    public void DeleteAudioVersion(Guid projectId, Guid versionId) =>
        DeleteDirectory(Path.Combine(Root, AudioVersionsDirectory, projectId.ToString("N"), versionId.ToString("N")));

    /// <summary>Removes the sound files of every audio version of a project.</summary>
    public void DeleteAudioVersionProject(Guid projectId) =>
        DeleteDirectory(Path.Combine(Root, AudioVersionsDirectory, projectId.ToString("N")));

    /// <summary>The audio versions' sound files of a project and their bytes.</summary>
    public FileUsage AudioVersionUsage(Guid projectId) => Usage(Path.Combine(Root, AudioVersionsDirectory, projectId.ToString("N")));

    /// <summary>
    /// Moves a file written elsewhere (an upload streamed to a temporary file) to a relative path made by this class.
    /// </summary>
    public string MoveInto(string source, string relative)
    {
        var full = Resolve(relative) ?? throw new InvalidOperationException("Invalid evidence path.");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.Move(source, full, overwrite: true);
        return relative;
    }

    /// <summary>A temporary file inside the storage directory, so moving it into place does not copy it.</summary>
    public string TemporaryFile()
    {
        var directory = Path.Combine(Root, "tmp");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, Guid.NewGuid().ToString("N") + ".part");
    }

    /// <summary>Removes every file uploaded to an audit.</summary>
    public void DeleteAudit(Guid auditId) => DeleteDirectory(Path.Combine(Root, AuditsDirectory, auditId.ToString("N")));

    /// <summary>Writes a file and returns its relative path.</summary>
    public Task<string> WriteAsync(Guid scanId, long pageId, string name, byte[] content, CancellationToken cancellationToken) =>
        WriteAsync(PathFor(scanId, pageId, name), content, cancellationToken);

    /// <summary>Writes a file at a relative path made by this class and returns the path.</summary>
    public async Task<string> WriteAsync(string relative, byte[] content, CancellationToken cancellationToken)
    {
        var full = Resolve(relative) ?? throw new InvalidOperationException("Invalid evidence path.");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        // Written next to the target and moved, so a reader never sees half a file.
        var temporary = full + ".tmp";
        await File.WriteAllBytesAsync(temporary, content, cancellationToken);
        File.Move(temporary, full, overwrite: true);
        return relative;
    }

    /// <summary>The absolute path of a stored relative path, or null if it points outside the storage directory.</summary>
    public string? Resolve(string? relative)
    {
        if (string.IsNullOrEmpty(relative) || Path.IsPathRooted(relative))
        {
            return null;
        }

        var full = Path.GetFullPath(Path.Combine(Root, relative));
        return full.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? full : null;
    }

    /// <summary>Removes the files of one page, for example before the page is checked again.</summary>
    public void DeletePage(Guid scanId, long pageId) =>
        DeleteDirectory(Path.Combine(Root, ScansDirectory, scanId.ToString("N"), pageId.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    /// <summary>Removes a stored file, if it is there.</summary>
    public void Delete(string? relative)
    {
        if (Resolve(relative) is { } full)
        {
            File.Delete(full);
        }
    }

    /// <summary>Removes every file of a scan.</summary>
    public void DeleteScan(Guid scanId) => DeleteDirectory(Path.Combine(Root, ScansDirectory, scanId.ToString("N")));

    /// <summary>The scans that have files.</summary>
    public IReadOnlyList<Guid> StoredScans()
    {
        var directory = Path.Combine(Root, ScansDirectory);
        if (!Directory.Exists(directory))
        {
            return [];
        }

        return [.. Directory.EnumerateDirectories(directory)
            .Select(Path.GetFileName)
            .Select(name => Guid.TryParseExact(name, "N", out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)];
    }

    /// <summary>Bytes stored for a scan.</summary>
    public long ScanSize(Guid scanId) => ScanUsage(scanId).Bytes;

    /// <summary>The files stored for a scan and their bytes.</summary>
    public FileUsage ScanUsage(Guid scanId) => Usage(Path.Combine(Root, ScansDirectory, scanId.ToString("N")));

    /// <summary>The files uploaded to an audit and their bytes.</summary>
    public FileUsage AuditUsage(Guid auditId) => Usage(Path.Combine(Root, AuditsDirectory, auditId.ToString("N")));

    /// <summary>Every file in the storage directory and their bytes.</summary>
    public FileUsage TotalUsage() => Usage(Root);

    private static FileUsage Usage(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return FileUsage.None;
        }

        var files = 0;
        long bytes = 0;
        foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            try
            {
                bytes += file.Length;
                files++;
            }
            catch (FileNotFoundException)
            {
                // Removed while counting.
            }
        }

        return new FileUsage(files, bytes);
    }

    private static void DeleteDirectory(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
            // Nothing stored.
        }
    }
}

/// <summary>A number of files and their size.</summary>
public readonly record struct FileUsage(int Files, long Bytes)
{
    public static readonly FileUsage None = new(0, 0);

    public static FileUsage operator +(FileUsage a, FileUsage b) => new(a.Files + b.Files, a.Bytes + b.Bytes);
}
