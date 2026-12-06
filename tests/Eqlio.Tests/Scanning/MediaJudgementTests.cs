using Eqlio.Core.Media;
using Eqlio.Core.Scans;

namespace Eqlio.Tests.Scanning;

public sealed class MediaJudgementTests
{
    private static InventoryMedia Video(bool captions = false, bool muted = false, bool hidden = false) =>
        new("#v", "video", "/v.mp4", captions, Autoplay: false, muted, Controls: true, Hidden: hidden);

    private static InventoryMedia Sound(bool controls = false, bool loop = false, double? duration = null, bool button = false) =>
        new("#a", "audio", "/a.mp3", Captions: false, Autoplay: true, Muted: false, controls, Loop: loop, Duration: duration, PauseNearby: button);

    [Fact]
    public void A_shown_video_with_sound_and_no_caption_track_fails()
    {
        Assert.True(MediaJudgement.IsCaptionFailure(Video()));
        Assert.False(MediaJudgement.IsCaptionFailure(Video(captions: true)));
        Assert.False(MediaJudgement.IsCaptionFailure(Video(muted: true)));
        Assert.False(MediaJudgement.IsCaptionFailure(Video(hidden: true)));
        Assert.Equal(MediaVerdict.Review, MediaJudgement.Verdict(MediaJudgement.Judge(Video(muted: true))));
    }

    [Fact]
    public void Sound_that_plays_by_itself_fails_only_when_it_is_long_and_nothing_can_stop_it()
    {
        Assert.True(MediaJudgement.IsAudioControlFailure(Sound(loop: true)));
        Assert.True(MediaJudgement.IsAudioControlFailure(Sound(duration: 10)));
        Assert.False(MediaJudgement.IsAudioControlFailure(Sound(duration: 2)));
        Assert.False(MediaJudgement.IsAudioControlFailure(Sound()));
        Assert.False(MediaJudgement.IsAudioControlFailure(Sound(controls: true, loop: true)));
        Assert.False(MediaJudgement.IsAudioControlFailure(Sound(loop: true, button: true)));

        // Three seconds or less needs no control at all.
        Assert.DoesNotContain(MediaJudgement.Judge(Sound(duration: 2)), f => f.Code == MediaFindingCode.AudioControl);
        Assert.Contains(MediaJudgement.Judge(Sound()), f => f is { Code: MediaFindingCode.AudioControl, Failure: false });
    }

    [Fact]
    public void Embedded_players_are_never_failures()
    {
        var player = new InventoryMedia("#p", "embed", "https://www.youtube.com/embed/x?autoplay=1", false, true, false, true, Provider: "youtube");
        var findings = MediaJudgement.Judge(player);
        Assert.All(findings, f => Assert.False(f.Failure));
        Assert.Contains(findings, f => f.Code == MediaFindingCode.Embed && f.Criteria.Contains("1.2.2"));
        Assert.Equal(MediaVerdict.Review, MediaJudgement.Verdict(findings));
    }

    [Fact]
    public void A_video_with_captions_and_descriptions_and_no_autoplay_has_nothing_found()
    {
        var video = Video(captions: true) with { Descriptions = true };
        Assert.Equal(MediaVerdict.None, MediaJudgement.Verdict(MediaJudgement.Judge(video)));
    }
}
