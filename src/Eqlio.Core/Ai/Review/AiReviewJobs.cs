using Hangfire;

namespace Eqlio.Core.Ai.Review;

/// <summary>Reads the pages of a run. Executed by the worker, which has the browser and the sign-in details.</summary>
public interface IAiReviewReader
{
    [AutomaticRetry(Attempts = 0)]
    Task ReadAsync(Guid runId, CancellationToken cancellationToken);
}

/// <summary>Asks the model about the pages of a run. Executed by the API's job server, which holds the key ring of the AI keys.</summary>
public interface IAiReviewer
{
    [AutomaticRetry(Attempts = 0)]
    Task ReviewAsync(Guid runId, CancellationToken cancellationToken);
}

/// <summary>Queues the two steps of a run.</summary>
public interface IAiReviewQueue
{
    void Read(Guid runId);

    void Review(Guid runId);
}

/// <summary>
/// Puts the steps on the same queues as alternative-text suggestions: reading pages on the worker's, asking the model on
/// the API's, apart from scans, fix checks and alerts.
/// </summary>
public sealed class HangfireAiReviewQueue(IBackgroundJobClient jobs) : IAiReviewQueue
{
    public void Read(Guid runId) =>
        jobs.Enqueue<IAiReviewReader>(AltText.HangfireAltTextQueue.CaptureQueue, reader => reader.ReadAsync(runId, CancellationToken.None));

    public void Review(Guid runId) =>
        jobs.Enqueue<IAiReviewer>(AltText.HangfireAltTextQueue.SuggestQueue, reviewer => reviewer.ReviewAsync(runId, CancellationToken.None));
}
