using Hangfire;

namespace Eqlio.Core.Reports;

/// <summary>Builds a waiting report. Enqueued by the API and executed by the worker, which has the browser for the PDF.</summary>
public interface IReportBuilder
{
    /// <summary>Builds the report with id <paramref name="reportId"/> unless it is ready or gone.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task BuildAsync(Guid reportId, CancellationToken cancellationToken);
}

/// <summary>Hands a report to whatever builds it.</summary>
public interface IReportQueue
{
    void Enqueue(Guid reportId);
}

/// <summary>Queues reports on their own queue, so they do not wait behind long scans.</summary>
public sealed class HangfireReportQueue(IBackgroundJobClient jobs) : IReportQueue
{
    public const string Queue = "reports";

    public void Enqueue(Guid reportId) =>
        jobs.Enqueue<IReportBuilder>(Queue, builder => builder.BuildAsync(reportId, CancellationToken.None));
}

/// <summary>Builds a waiting audit report. Enqueued by the API and executed by the worker.</summary>
public interface IAuditReportBuilder
{
    /// <summary>Builds the audit report with id <paramref name="reportId"/> unless it is ready or gone.</summary>
    [AutomaticRetry(Attempts = 0)]
    Task BuildAsync(Guid reportId, CancellationToken cancellationToken);
}

/// <summary>Hands an audit report to whatever builds it.</summary>
public interface IAuditReportQueue
{
    void Enqueue(Guid reportId);
}

/// <summary>Queues audit reports on the reports queue.</summary>
public sealed class HangfireAuditReportQueue(IBackgroundJobClient jobs) : IAuditReportQueue
{
    public void Enqueue(Guid reportId) =>
        jobs.Enqueue<IAuditReportBuilder>(HangfireReportQueue.Queue, builder => builder.BuildAsync(reportId, CancellationToken.None));
}
