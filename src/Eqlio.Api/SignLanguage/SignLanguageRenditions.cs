using System.Diagnostics;
using System.Threading.Channels;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.SignLanguage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.SignLanguage;

/// <summary>
/// Makes smaller H.264 copies of uploaded sign-language videos with ffmpeg, one video at a time, when
/// <c>SignLanguage:Ffmpeg</c> names the program. Without it nothing runs and visitors get the uploaded file. Videos
/// still waiting when the API stopped are picked up again at start.
/// </summary>
public sealed class SignLanguageRenditions(
    IServiceScopeFactory scopes, EvidenceStore store, IOptions<SignLanguageOptions> options, ILogger<SignLanguageRenditions> logger)
    : BackgroundService
{
    private readonly Channel<Guid> queue = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(Guid videoId) => queue.Writer.TryWrite(videoId);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.MakesRenditions)
        {
            return;
        }

        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            try
            {
                foreach (var id in await db.SignLanguageVideos.Where(v => v.RenditionStatus == RenditionStatus.Pending).Select(v => v.Id).ToListAsync(stoppingToken))
                {
                    Enqueue(id);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not read the sign-language videos waiting for smaller copies.");
            }
        }

        await foreach (var id in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await MakeAsync(id, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Making smaller copies of sign-language video {Video} failed.", id);
            }
        }
    }

    private async Task MakeAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var video = await db.SignLanguageVideos.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (video is null || video.RenditionStatus != RenditionStatus.Pending || store.Resolve(video.FilePath) is not { } source)
        {
            return;
        }

        var settings = options.Value;
        var made = new List<SignLanguageRendition>();
        var failed = false;
        foreach (var height in settings.Heights.Where(h => h is >= 144 and <= 2160).Distinct().OrderDescending())
        {
            var relative = EvidenceStore.SignLanguagePathFor(video.ProjectId, video.Id, SignLanguagePublicEndpoints.RenditionName(height));
            var target = store.Resolve(relative)!;
            var temporary = store.TemporaryFile() + ".mp4";
            if (await RunAsync(settings, source, temporary, height, cancellationToken))
            {
                store.MoveInto(temporary, relative);
                made.Add(new SignLanguageRendition(height, relative, new FileInfo(target).Length));
            }
            else
            {
                File.Delete(temporary);
                failed = true;
                break;
            }
        }

        // Deleted meanwhile: its directory is gone and the copies with it.
        if (!await db.SignLanguageVideos.AnyAsync(v => v.Id == id, cancellationToken))
        {
            store.DeleteSignLanguageVideo(video.ProjectId, video.Id);
            return;
        }

        video.Renditions = failed ? [] : made;
        video.RenditionStatus = failed ? RenditionStatus.Failed : RenditionStatus.Done;
        if (failed)
        {
            foreach (var rendition in made)
            {
                store.Delete(rendition.FilePath);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> RunAsync(SignLanguageOptions settings, string source, string target, int height, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(settings.Ffmpeg!)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        // Never larger than the uploaded video; even width for H.264; streamable from the start (faststart).
        foreach (var argument in new[]
        {
            "-nostdin", "-hide_banner", "-loglevel", "error", "-y", "-i", source,
            "-vf", $"scale=-2:'min({height},ih)'", "-c:v", "libx264", "-preset", "veryfast", "-crf", "26",
            "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "96k", "-movflags", "+faststart", "-f", "mp4", target,
        })
        {
            start.ArgumentList.Add(argument);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.FfmpegTimeoutSeconds));
        try
        {
            using var process = Process.Start(start)!;
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            _ = process.StandardOutput.ReadToEndAsync(timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                throw;
            }

            if (process.ExitCode != 0)
            {
                logger.LogWarning("ffmpeg ended with {Code}: {Errors}", process.ExitCode, (await errors).Trim());
                return false;
            }

            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("ffmpeg took longer than {Seconds} seconds.", settings.FfmpegTimeoutSeconds);
            return false;
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            logger.LogWarning(exception, "ffmpeg could not be started: {Path}", settings.Ffmpeg);
            return false;
        }
    }
}
