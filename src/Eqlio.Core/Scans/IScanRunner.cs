namespace Eqlio.Core.Scans;

/// <summary>Runs a queued scan. Enqueued by the API and executed by the worker.</summary>
public interface IScanRunner
{
    Task RunAsync(Guid scanId, CancellationToken cancellationToken);
}
