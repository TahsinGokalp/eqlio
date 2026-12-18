using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.AudioVersions;

/// <summary>Asks the configured speech engine for the sound of one sentence.</summary>
public sealed class SpeechEngine(IHttpClientFactory clients, IOptions<AudioVersionOptions> options)
{
    public const string HttpClientName = "speech";

    /// <summary>The longest answer accepted for one sentence.</summary>
    private const long MaxBytes = 20L * 1024 * 1024;

    public async Task<byte[]> SpeakAsync(string text, string language, CancellationToken cancellationToken)
    {
        var settings = options.Value.Speech;
        if (!settings.IsConfigured)
        {
            throw new SpeechException("No speech engine is configured.");
        }

        var voice = settings.VoiceFor(language);
        var client = clients.CreateClient(HttpClientName);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, settings.TimeoutSeconds)));
        using var request = new HttpRequestMessage(HttpMethod.Post, Address(settings));
        if (settings.EngineName == SpeechOptions.Piper)
        {
            // Piper's HTTP server: {"text": …, "voice": …}, answered with a WAV file. A voice it does not have is
            // answered with its default voice, so the voice names in the settings must match the server's files.
            request.Content = JsonContent.Create(voice is null
                ? new Dictionary<string, string> { ["text"] = text }
                : new Dictionary<string, string> { ["text"] = text, ["voice"] = voice });
        }
        else
        {
            request.Content = JsonContent.Create(new Dictionary<string, string>
            {
                ["model"] = settings.Model!,
                ["input"] = text,
                ["voice"] = voice!,
                ["response_format"] = settings.AudioFormat.Extension == "ogg" ? "opus" : settings.AudioFormat.Extension,
            });
            if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            }
        }

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpeechException($"The speech engine did not answer within {settings.TimeoutSeconds} seconds.");
        }
        catch (HttpRequestException exception)
        {
            throw new SpeechException($"The speech engine could not be reached: {exception.Message}");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new SpeechException($"The speech engine answered {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            if (response.Content.Headers.ContentLength > MaxBytes)
            {
                throw new SpeechException("The speech engine's answer is too large.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
            {
                if (buffer.Length + read > MaxBytes)
                {
                    throw new SpeechException("The speech engine's answer is too large.");
                }

                buffer.Write(chunk, 0, read);
            }

            var bytes = buffer.ToArray();
            if (!LooksLikeAudio(bytes, settings.AudioFormat.Extension))
            {
                throw new SpeechException("The speech engine did not answer with audio.");
            }

            return bytes;
        }
    }

    /// <summary>
    /// Piper's server takes the text at <c>/synthesize</c> (Piper 1.5 and later): it is added to an address without a
    /// path, and an address with one (an older server's <c>/</c> behind a proxy, say) is used as it is.
    /// </summary>
    public static Uri Address(SpeechOptions settings)
    {
        var uri = new Uri(settings.Url!);
        if (settings.EngineName == SpeechOptions.Piper)
        {
            return uri.AbsolutePath is "/" or "" ? new Uri(uri, "/synthesize") : uri;
        }

        return new Uri(settings.Url!.TrimEnd('/') + "/audio/speech");
    }

    /// <summary>Whether the bytes start like the format asked for (an error page sent with 200 is no audio).</summary>
    public static bool LooksLikeAudio(byte[] bytes, string extension) => extension switch
    {
        "wav" => bytes.Length > 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WAVE"u8),
        "ogg" => bytes.Length > 4 && bytes.AsSpan(0, 4).SequenceEqual("OggS"u8),
        // An MP3 file starts with an ID3 tag or a frame's sync bits.
        _ => bytes.Length > 3 && (bytes.AsSpan(0, 3).SequenceEqual("ID3"u8) || (bytes[0] == 0xFF && (bytes[1] & 0xE0) == 0xE0)),
    };
}

public sealed class SpeechException(string message) : Exception(message);
