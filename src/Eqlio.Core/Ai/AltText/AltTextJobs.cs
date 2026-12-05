using Hangfire;

namespace Eqlio.Core.Ai.AltText;

/// <summary>Takes queued images from their pages. Executed by the worker, which has the browser and the sign-in details.</summary>
public interface IAltTextCapturer
{
    /// <summary>Opens each page once, takes its queued images and what surrounds them, and hands them on for suggestions.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task CaptureAsync(Guid[] suggestionIds, CancellationToken cancellationToken);
}

/// <summary>Asks the model for suggestions. Executed by the API's job server, which holds the key ring of the AI keys.</summary>
public interface IAltTextSuggester
{
    [AutomaticRetry(Attempts = 0)]
    Task SuggestAsync(Guid[] suggestionIds, CancellationToken cancellationToken);
}

/// <summary>Queues the two steps of a batch of suggestions.</summary>
public interface IAltTextQueue
{
    void Capture(IReadOnlyList<Guid> suggestionIds);

    void Suggest(IReadOnlyList<Guid> suggestionIds);
}

/// <summary>
/// Puts the steps on queues of their own: taking images on the worker's, asking the model on the API's. A batch of a
/// whole scan can take a while and must not hold back scans, fix checks or alerts.
/// </summary>
public sealed class HangfireAltTextQueue(IBackgroundJobClient jobs) : IAltTextQueue
{
    public const string CaptureQueue = "alt-text";
    public const string SuggestQueue = "alt-text-ai";

    public void Capture(IReadOnlyList<Guid> suggestionIds) =>
        jobs.Enqueue<IAltTextCapturer>(CaptureQueue, capturer => capturer.CaptureAsync(suggestionIds.ToArray(), CancellationToken.None));

    public void Suggest(IReadOnlyList<Guid> suggestionIds) =>
        jobs.Enqueue<IAltTextSuggester>(SuggestQueue, suggester => suggester.SuggestAsync(suggestionIds.ToArray(), CancellationToken.None));
}
