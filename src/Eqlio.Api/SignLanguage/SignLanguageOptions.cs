namespace Eqlio.Api.SignLanguage;

/// <summary>Limits of uploaded sign-language videos and the optional smaller copies (<c>SignLanguage</c> settings).</summary>
public sealed class SignLanguageOptions
{
    public const string Section = "SignLanguage";

    /// <summary>The largest file accepted, in bytes: 500 MB unless set.</summary>
    public long MaxBytes { get; set; } = 500L * 1024 * 1024;

    /// <summary>The longest video accepted, in seconds: 20 minutes unless set.</summary>
    public int MaxSeconds { get; set; } = 20 * 60;

    /// <summary>
    /// The ffmpeg program that makes smaller copies (a name on the path or a full path); empty, the default, makes
    /// none and visitors get the uploaded file only.
    /// </summary>
    public string? Ffmpeg { get; set; }

    /// <summary>The heights of the smaller copies, in pixels; a copy is never larger than the uploaded video.</summary>
    public int[] Heights { get; set; } = [720, 360];

    /// <summary>How long ffmpeg may take for one copy.</summary>
    public int FfmpegTimeoutSeconds { get; set; } = 30 * 60;

    public bool MakesRenditions => !string.IsNullOrWhiteSpace(Ffmpeg) && Heights.Length > 0;
}
