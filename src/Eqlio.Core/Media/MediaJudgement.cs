using Eqlio.Core.Scans;

namespace Eqlio.Core.Media;

/// <summary>What a medium on a page asks a person to check, or fails for certain (<c>docs/media.md</c>).</summary>
public enum MediaFindingCode
{
    /// <summary>A video without a captions or subtitles track (1.2.2).</summary>
    Captions,

    /// <summary>A video without an audio description track: described in its sound, in a separate version or a transcript? (1.2.3, 1.2.5)</summary>
    Descriptions,

    /// <summary>Audio only: is there a transcript? (1.2.1)</summary>
    Transcript,

    /// <summary>Sound that starts by itself: can it be paused or muted? (1.4.2)</summary>
    AudioControl,

    /// <summary>A video that starts by itself and goes on: can it be paused? (2.2.2)</summary>
    Pause,

    /// <summary>An embedded player: captions, descriptions and transcript cannot be seen from outside (1.2.1, 1.2.2, 1.2.3, 1.2.5).</summary>
    Embed,
}

/// <summary>One thing to check about a medium; <paramref name="Failure"/> when the page shows the problem for certain.</summary>
/// <param name="Criteria">The WCAG success criteria it belongs to, such as <c>1.2.2</c>.</param>
public sealed record MediaFinding(MediaFindingCode Code, bool Failure, IReadOnlyList<string> Criteria);

/// <summary>How a medium on a page is listed: a failure, something to review, or nothing found automatically.</summary>
public enum MediaVerdict
{
    Failure,
    Review,
    None,
}

/// <summary>
/// Decides what a medium found on a page means. Only what the page shows for certain is a failure: a video, shown and
/// not muted, without any captions or subtitles track, and sound that starts by itself, goes on for more than three
/// seconds and has neither the browser's controls nor a button next to it. Everything else is for a person to review;
/// embedded players always are, as their captions cannot be known without asking their service, which the scan never does.
/// </summary>
public static class MediaJudgement
{
    /// <summary>Sound that stops within this many seconds needs no control (1.4.2).</summary>
    public const double AudioControlSeconds = 3;

    /// <summary>Movement that stops within this many seconds needs no pause (2.2.2).</summary>
    public const double PauseSeconds = 5;

    private static readonly string[] CaptionCriteria = ["1.2.2"];
    private static readonly string[] DescriptionCriteria = ["1.2.3", "1.2.5"];
    private static readonly string[] TranscriptCriteria = ["1.2.1"];
    private static readonly string[] AudioControlCriteria = ["1.4.2"];
    private static readonly string[] PauseCriteria = ["2.2.2"];
    private static readonly string[] EmbedCriteria = ["1.2.1", "1.2.2", "1.2.3", "1.2.5"];

    public static IReadOnlyList<MediaFinding> Judge(InventoryMedia media)
    {
        var findings = new List<MediaFinding>();
        switch (media.Kind)
        {
            case "video":
                if (!media.Captions)
                {
                    findings.Add(new MediaFinding(MediaFindingCode.Captions, IsCaptionFailure(media), CaptionCriteria));
                }

                if (!media.Descriptions)
                {
                    findings.Add(new MediaFinding(MediaFindingCode.Descriptions, false, DescriptionCriteria));
                }

                break;
            case "audio":
                findings.Add(new MediaFinding(MediaFindingCode.Transcript, false, TranscriptCriteria));
                break;
            default:
                findings.Add(new MediaFinding(MediaFindingCode.Embed, false, EmbedCriteria));
                break;
        }

        if (media.Autoplay && !media.Muted && !EndsWithin(media, AudioControlSeconds))
        {
            findings.Add(new MediaFinding(MediaFindingCode.AudioControl, IsAudioControlFailure(media), AudioControlCriteria));
        }

        if (media.Kind == "video" && media.Autoplay && !media.Controls && !media.Hidden && !EndsWithin(media, PauseSeconds))
        {
            findings.Add(new MediaFinding(MediaFindingCode.Pause, false, PauseCriteria));
        }

        return findings;
    }

    public static MediaVerdict Verdict(IReadOnlyList<MediaFinding> findings) =>
        findings.Any(f => f.Failure) ? MediaVerdict.Failure
        : findings.Count > 0 ? MediaVerdict.Review
        : MediaVerdict.None;

    /// <summary>
    /// A video shown as the page loads, not muted, without a track of the kind captions or subtitles. A muted video
    /// may have no sound at all, and a hidden one may never be shown; both are left for review.
    /// </summary>
    public static bool IsCaptionFailure(InventoryMedia media) =>
        media.Kind == "video" && !media.Captions && !media.Muted && !media.Hidden;

    /// <summary>
    /// A video or audio element that starts by itself with its sound on, plays for more than three seconds (or loops),
    /// and has neither the browser's controls nor a button next to it. A length the browser could not read, or a
    /// button that may be the page's own control, leaves it for review.
    /// </summary>
    public static bool IsAudioControlFailure(InventoryMedia media) =>
        media.Kind is "video" or "audio" && media.Autoplay && !media.Muted && !media.Controls && !media.PauseNearby &&
        (media.Loop || media.Duration > AudioControlSeconds);

    private static bool EndsWithin(InventoryMedia media, double seconds) =>
        !media.Loop && media.Duration is { } duration && duration <= seconds;
}
