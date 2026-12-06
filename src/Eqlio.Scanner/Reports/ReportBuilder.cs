using System.Diagnostics;
using System.Text;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Reports;

/// <summary>Builds a waiting report: reads the scan's results, writes the HTML file and prints it to the PDF.</summary>
public sealed class ReportBuilder(
    EqlioDbContext db, PageScanner scanner, EvidenceStore evidence, TimeProvider time, ILogger<ReportBuilder> logger) : IReportBuilder
{
    /// <summary>How long printing one report may take before it is given up.</summary>
    public static readonly TimeSpan PrintTimeout = TimeSpan.FromMinutes(10);

    public async Task BuildAsync(Guid reportId, CancellationToken cancellationToken)
    {
        // A report that is running already belongs to a worker that stopped; it is built again.
        var claimed = await db.ScanReports
            .Where(r => r.Id == reportId && (r.Status == ScanReportStatus.Pending || r.Status == ScanReportStatus.Running))
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, ScanReportStatus.Running)
                .SetProperty(r => r.StartedAt, time.GetUtcNow()), cancellationToken);
        if (claimed == 0)
        {
            logger.LogInformation("Report {ReportId} is not waiting; nothing to do", reportId);
            return;
        }

        var report = await db.ScanReports.AsNoTracking().FirstAsync(r => r.Id == reportId, cancellationToken);
        string? htmlPath = null;
        string? pdfPath = null;
        try
        {
            var watch = Stopwatch.StartNew();
            var data = await ReportQuery.LoadAsync(
                           db, report.ScanId, report.Language, report.CreatedAt, report.Detail, report.InstallationUrl, cancellationToken)
                       ?? throw new InvalidOperationException("The scan no longer exists.");
            var projectId = await db.Scans.Where(s => s.Id == report.ScanId).Select(s => (Guid?)s.ProjectId).FirstOrDefaultAsync(cancellationToken);
            data = data with { Brand = await ReportBrand.LoadAsync(db, projectId, cancellationToken) };
            if (report.IncludeSummary)
            {
                data = data with
                {
                    AiSummary = await db.ScanSummaries
                        .AsNoTracking()
                        .Where(s => s.ScanId == report.ScanId && s.Language == report.Language)
                        .Select(s => new ReportSummary(s.Text, s.Model, s.CreatedAt))
                        .FirstOrDefaultAsync(cancellationToken),
                };
            }

            var rendered = ReportHtml.Render(data);
            var html = Encoding.UTF8.GetBytes(rendered.Html);
            htmlPath = await evidence.WriteAsync(EvidenceStore.ReportPathFor(report.ScanId, report.Id, "html"), html, cancellationToken);
            var htmlMilliseconds = (int)watch.ElapsedMilliseconds;

            watch.Restart();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(PrintTimeout);
            byte[] pdf;
            await using (var context = await scanner.OpenReportContextAsync())
            {
                pdf = await ReportPdf.PrintAsync(context, rendered, report.Language, timeout.Token).WaitAsync(timeout.Token);
            }

            pdfPath = await evidence.WriteAsync(EvidenceStore.ReportPathFor(report.ScanId, report.Id, "pdf"), pdf, cancellationToken);
            var pdfMilliseconds = (int)watch.ElapsedMilliseconds;

            await db.ScanReports
                .Where(r => r.Id == reportId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, ScanReportStatus.Ready)
                    .SetProperty(r => r.HtmlPath, htmlPath)
                    .SetProperty(r => r.PdfPath, pdfPath)
                    .SetProperty(r => r.HtmlBytes, html.LongLength)
                    .SetProperty(r => r.PdfBytes, pdf.LongLength)
                    .SetProperty(r => r.HtmlMilliseconds, htmlMilliseconds)
                    .SetProperty(r => r.PdfMilliseconds, pdfMilliseconds)
                    .SetProperty(r => r.IssueCount, data.Issues.Count + data.BestPractices.Count)
                    .SetProperty(r => r.Error, (string?)null)
                    .SetProperty(r => r.FinishedAt, time.GetUtcNow()), CancellationToken.None);
            logger.LogInformation(
                "Report {ReportId} of scan {ScanId} built: {Issues} issues, HTML {HtmlMs} ms ({HtmlBytes} bytes), PDF {PdfMs} ms ({PdfBytes} bytes)",
                reportId, report.ScanId, data.Issues.Count + data.BestPractices.Count, htmlMilliseconds, html.Length, pdfMilliseconds, pdf.Length);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Report {ReportId} of scan {ScanId} could not be built", reportId, report.ScanId);
            evidence.Delete(htmlPath);
            evidence.Delete(pdfPath);
            var message = exception.Message.Length > ScanReport.ErrorMaxLength
                ? exception.Message[..ScanReport.ErrorMaxLength]
                : exception.Message;
            await db.ScanReports
                .Where(r => r.Id == reportId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, ScanReportStatus.Failed)
                    .SetProperty(r => r.Error, message)
                    .SetProperty(r => r.FinishedAt, time.GetUtcNow()), CancellationToken.None);
        }
    }
}
