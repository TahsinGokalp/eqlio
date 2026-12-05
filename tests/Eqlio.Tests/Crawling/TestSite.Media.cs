using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// A page with media: a video with captions, one without (and a transcript link next to it), a muted video that
/// plays by itself, sound that plays by itself with and without a button next to it, and two embedded players. One
/// player stands for a third-party service and is served by this site under <c>/player/</c>, so its requests are counted.
/// </summary>
public sealed partial class TestSite
{
    /// <summary>Four seconds of silence as an 8 kHz, 8-bit mono WAV file.</summary>
    public static byte[] Tone { get; } = Wav(TimeSpan.FromSeconds(4));

    private static byte[] Wav(TimeSpan length)
    {
        const int rate = 8000;
        var samples = (int)(rate * length.TotalSeconds);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate);
        writer.Write((short)1);
        writer.Write((short)8);
        writer.Write("data"u8);
        writer.Write(samples);
        writer.Write(Enumerable.Repeat((byte)128, samples).ToArray());
        writer.Flush();
        return stream.ToArray();
    }

    private void MapMediaPages()
    {
        _app.MapGet("/media", () => Results.Content(
            """
            <!doctype html><html lang="en"><head><meta charset="utf-8"><title>Media</title></head><body><main>
            <h1>Media</h1>
            <figure><video id="captioned" src="/media/tone.wav" controls><track kind="captions" src="/media/captions.vtt" srclang="en" label="English"></video><figcaption>With captions</figcaption></figure>
            <figure><video id="plain" src="/media/tone.wav" controls></video><figcaption>Without captions</figcaption><p><a href="/media/transcript">Read the transcript</a></p></figure>
            <figure><video id="background" src="/media/tone.wav" muted autoplay loop playsinline></video></figure>
            <div><audio id="sound" src="/media/tone.wav" autoplay loop></audio></div>
            <div><audio id="sound-button" src="/media/tone.wav" autoplay loop></audio><button type="button">Stop the music</button></div>
            <iframe id="youtube" src="https://www.youtube-nocookie.com/embed/abc" title="Launch film" allowfullscreen></iframe>
            <iframe id="player" src="/player/embed/clip" title="Interview" allow="fullscreen; autoplay"></iframe>
            <iframe id="map" src="/media/map" title="Map"></iframe>
            </main></body></html>
            """,
            "text/html; charset=utf-8"));
        _app.MapGet("/media/transcript", () => Page("Transcript", "<p>What was said.</p>"));
        _app.MapGet("/media/map", () => Page("Map", "<p>A map.</p>"));
        _app.MapGet("/media/tone.wav", () => Results.Bytes(Tone, "audio/wav", enableRangeProcessing: true));
        _app.MapGet("/media/captions.vtt", () => Results.Text("WEBVTT\n\n00:00.000 --> 00:04.000\n[Silence]\n", "text/vtt"));
        _app.MapGet("/player/embed/clip", () => Page("Player", "<p>A player.</p>"));
    }
}
