using System.Threading.Channels;
using Eqlio.Core.Data;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.AudioVersions;

/// <summary>
/// Makes the server-side audio of audio versions with the configured speech engine, one version at a time and one
/// file per reading unit (each heading and sentence), so the page can highlight what it plays. Runs only when someone
/// asks for a version's audio; versions still waiting when the API stopped are picked up again at start. A version
/// changed while its audio is made gets none: its files are removed and it is asked for again.
/// </summary>
public sealed class AudioVersionAudio(
    IServiceScopeFactory scopes, EvidenceStore store, SpeechEngine engine, IOptions<AudioVersionOptions> options,
    ILogger<AudioVersionAudio> logger)
    : BackgroundService
{
    private readonly Channel<Guid> queue = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(Guid versionId) => queue.Writer.TryWrite(versionId);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            try
            {
                foreach (var id in await db.AudioVersions.Where(v => v.AudioStatus == AudioStatus.Pending).Select(v => v.Id).ToListAsync(stoppingToken))
                {
                    Enqueue(id);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not read the audio versions waiting for audio.");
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
                logger.LogWarning(exception, "Making the audio of audio version {Version} failed.", id);
            }
        }
    }

    private async Task MakeAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var version = await db.AudioVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (version is null || version.AudioStatus != AudioStatus.Pending)
        {
            return;
        }

        var settings = options.Value.Speech;
        var (contentType, extension) = settings.AudioFormat;
        var units = Sentences.Of(version.Sections);
        store.DeleteAudioVersion(version.ProjectId, version.Id);
        long bytes = 0;
        string? error = null;
        try
        {
            foreach (var unit in units)
            {
                var sound = await engine.SpeakAsync(unit.Text, version.Language, cancellationToken);
                var temporary = store.TemporaryFile();
                await File.WriteAllBytesAsync(temporary, sound, cancellationToken);
                store.MoveInto(temporary, EvidenceStore.AudioVersionPathFor(version.ProjectId, version.Id, unit.Index, extension));
                bytes += sound.Length;

                // Every few files: stop when the version was changed or its audio removed meanwhile.
                if (unit.Index % 20 == 19 && !await StillWantedAsync(db, version, cancellationToken))
                {
                    store.DeleteAudioVersion(version.ProjectId, version.Id);
                    return;
                }
            }
        }
        catch (SpeechException exception)
        {
            error = exception.Message;
        }

        if (!await StillWantedAsync(db, version, cancellationToken))
        {
            store.DeleteAudioVersion(version.ProjectId, version.Id);
            return;
        }

        if (error is not null)
        {
            store.DeleteAudioVersion(version.ProjectId, version.Id);
        }

        await db.AudioVersions.Where(v => v.Id == id && v.UpdatedAt == version.UpdatedAt && v.AudioStatus == AudioStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(v => v.AudioStatus, error is null ? AudioStatus.Done : AudioStatus.Failed)
                .SetProperty(v => v.AudioError, error)
                .SetProperty(v => v.AudioSentences, error is null ? units.Count : 0)
                .SetProperty(v => v.AudioBytes, error is null ? bytes : 0)
                .SetProperty(v => v.AudioContentType, error is null ? contentType : null)
                .SetProperty(v => v.AudioVoice, error is null ? settings.VoiceFor(version.Language) : null), cancellationToken);
        if (error is not null)
        {
            logger.LogWarning("Making the audio of audio version {Version} failed: {Error}", id, error);
        }
    }

    /// <summary>The version is unchanged and its audio still asked for.</summary>
    private static Task<bool> StillWantedAsync(EqlioDbContext db, AudioVersion version, CancellationToken cancellationToken) =>
        db.AudioVersions.AnyAsync(v => v.Id == version.Id && v.UpdatedAt == version.UpdatedAt && v.AudioStatus == AudioStatus.Pending, cancellationToken);
}
