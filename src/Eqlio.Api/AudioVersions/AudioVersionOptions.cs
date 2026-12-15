using Eqlio.Core.Documents.AudioVersions;

namespace Eqlio.Api.AudioVersions;

/// <summary>Limits of audio versions and the optional speech engine that makes their audio on the server (<c>AudioVersions</c> settings).</summary>
public sealed class AudioVersionOptions
{
    public const string Section = "AudioVersions";

    /// <summary>The largest document accepted, in bytes: 50 MB unless set.</summary>
    public long MaxBytes { get; set; } = 50L * 1024 * 1024;

    /// <summary>The most audio an exported page may carry inside it, in bytes: 200 MB unless set.</summary>
    public long MaxExportAudioBytes { get; set; } = 200L * 1024 * 1024;

    public SpeechOptions Speech { get; set; } = new();
}

/// <summary>
/// A speech engine the installation runs or uses: none by default, when the listening page reads with the browser's
/// own voices and nothing is made on the server. The document's text is sent to it only when someone asks for the
/// audio of a version.
/// </summary>
public sealed class SpeechOptions
{
    /// <summary><c>piper</c> (a Piper HTTP server) or <c>openai</c> (an OpenAI-compatible <c>/audio/speech</c> endpoint); empty for none.</summary>
    public string? Engine { get; set; }

    /// <summary>
    /// For Piper, the server's address (<c>http://piper:5000</c>), to which <c>/synthesize</c> is added when it has no
    /// path; for an OpenAI-compatible service, its API's base address (<c>https://api.openai.com/v1</c>), to which
    /// <c>/audio/speech</c> is added.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>The key sent as a bearer token to an OpenAI-compatible service.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The model of an OpenAI-compatible service.</summary>
    public string? Model { get; set; }

    /// <summary>The voice for languages without one of their own in <see cref="Voices"/>.</summary>
    public string? Voice { get; set; }

    /// <summary>
    /// Voices by language (<c>tr</c>, <c>de</c>, <c>en-GB</c>): for Piper the voice's name as the server knows it
    /// (<c>tr_TR-dfki-medium</c>). When this lists languages, only they can be made, unless <see cref="Voice"/> is set.
    /// </summary>
    public Dictionary<string, string> Voices { get; set; } = [];

    /// <summary>The audio format asked of an OpenAI-compatible service: <c>mp3</c> (the default), <c>opus</c> or <c>wav</c>.</summary>
    public string Format { get; set; } = "mp3";

    /// <summary>How long one sentence may take.</summary>
    public int TimeoutSeconds { get; set; } = 60;

    public const string Piper = "piper";
    public const string OpenAi = "openai";

    public string? EngineName => Engine?.Trim().ToLowerInvariant() switch
    {
        Piper => Piper,
        OpenAi => OpenAi,
        _ => null,
    };

    public bool IsConfigured =>
        EngineName is not null
        && Uri.TryCreate(Url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
        && (EngineName != OpenAi || (!string.IsNullOrWhiteSpace(Model) && (!string.IsNullOrWhiteSpace(Voice) || Voices.Count > 0)));

    /// <summary>The host the text is sent to, for people to see before they ask for audio.</summary>
    public string? Host => Uri.TryCreate(Url, UriKind.Absolute, out var uri) ? uri.Authority : null;

    /// <summary>The voice for a language: its own, its primary language's, or the default; null when there is none.</summary>
    public string? VoiceFor(string language)
    {
        var voices = new Dictionary<string, string>(Voices, StringComparer.OrdinalIgnoreCase);
        if (voices.TryGetValue(language, out var voice) || voices.TryGetValue(Languages.Primary(language), out voice))
        {
            return voice;
        }

        return string.IsNullOrWhiteSpace(Voice) ? null : Voice;
    }

    /// <summary>Whether audio can be made for a language: a voice is set for it, or Piper serves one voice for every language.</summary>
    public bool Speaks(string language) =>
        IsConfigured && (VoiceFor(language) is not null || (EngineName == Piper && Voices.Count == 0));

    /// <summary>The media type and file extension of what the engine sends back.</summary>
    public (string ContentType, string Extension) AudioFormat => EngineName == Piper
        ? ("audio/wav", "wav")
        : Format.Trim().ToLowerInvariant() switch
        {
            "wav" => ("audio/wav", "wav"),
            "opus" => ("audio/ogg", "ogg"),
            _ => ("audio/mpeg", "mp3"),
        };
}
