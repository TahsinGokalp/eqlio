namespace Eqlio.Core.Evidence;

/// <summary>Why an issue has no screenshot. Stored as text so the interface can translate it.</summary>
public enum ScreenshotSkip
{
    /// <summary>The element's selector matched nothing, for example inside a frame or shadow root.</summary>
    NotFound,

    /// <summary>The element is not rendered or not visible (hidden, transparent).</summary>
    Hidden,

    /// <summary>The element has no width or no height.</summary>
    ZeroSize,

    /// <summary>The page already has as many screenshots of this rule as allowed.</summary>
    Limit,

    /// <summary>The image was larger than allowed even at a lower quality.</summary>
    TooLarge,

    /// <summary>Taking or saving the screenshot failed.</summary>
    Failed,
}
