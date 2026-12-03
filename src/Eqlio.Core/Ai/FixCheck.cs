using Hangfire;

namespace Eqlio.Core.Ai;

/// <summary>Checks a suggested fix against its rule. Enqueued by the API and executed by the worker, which has the browser.</summary>
public interface IFixChecker
{
    /// <summary>Checks the fix with id <paramref name="fixId"/> if it is still waiting, and records the result on it.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task CheckAsync(Guid fixId, CancellationToken cancellationToken);
}

/// <summary>Hands a fix to whatever checks it.</summary>
public interface IFixCheckQueue
{
    void Enqueue(Guid fixId);
}

/// <summary>Queues fix checks on their own queue, so they do not wait behind long scans.</summary>
public sealed class HangfireFixCheckQueue(IBackgroundJobClient jobs) : IFixCheckQueue
{
    public const string Queue = "fixes";

    public void Enqueue(Guid fixId) =>
        jobs.Enqueue<IFixChecker>(Queue, checker => checker.CheckAsync(fixId, CancellationToken.None));
}
