using System.Text;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Conformance;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Statements;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Reports;

/// <summary>Builds a waiting audit report: reads the audit's table, writes the HTML file and prints it to the PDF.</summary>
public sealed class AuditReportBuilder(
    EqlioDbContext db, PageScanner scanner, EvidenceStore evidence, TimeProvider time, ILogger<AuditReportBuilder> logger) : IAuditReportBuilder
{
    public async Task BuildAsync(Guid reportId, CancellationToken cancellationToken)
    {
        // A report that is running already belongs to a worker that stopped; it is built again.
        var claimed = await db.AuditReports
            .Where(r => r.Id == reportId && (r.Status == ScanReportStatus.Pending || r.Status == ScanReportStatus.Running))
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, ScanReportStatus.Running)
                .SetProperty(r => r.StartedAt, time.GetUtcNow()), cancellationToken);
        if (claimed == 0)
        {
            logger.LogInformation("Audit report {ReportId} is not waiting; nothing to do", reportId);
            return;
        }

        var report = await db.AuditReports.AsNoTracking().FirstAsync(r => r.Id == reportId, cancellationToken);
        string? htmlPath = null;
        string? pdfPath = null;
        try
        {
            var projectId = await db.Audits.Where(a => a.Id == report.AuditId).Select(a => (Guid?)a.ProjectId).FirstOrDefaultAsync(cancellationToken);
            var brand = await ReportBrand.LoadAsync(db, projectId, cancellationToken);
            RenderedReport rendered;
            if (report.Kind == AuditReportKind.Conformance)
            {
                var conformance = await ConformanceView.LoadAsync(db, report.ConformanceReportId ?? Guid.Empty, report.AuditId, null, cancellationToken)
                                  ?? throw new InvalidOperationException("The conformance report no longer exists.");
                rendered = ConformanceHtml.Render(conformance, brand);
            }
            else if (report.Kind == AuditReportKind.Statement)
            {
                var statement = await StatementView.LoadAsync(db, report.StatementId ?? Guid.Empty, report.AuditId, null, cancellationToken)
                                ?? throw new InvalidOperationException("The statement no longer exists.");
                rendered = StatementHtml.Render(statement, brand);
            }
            else if (report.Kind == AuditReportKind.Review)
            {
                var review = await TurkeyReview.LoadAsync(db, report.AuditId, null, cancellationToken)
                             ?? throw new InvalidOperationException("The audit no longer exists or is not an audit against the Turkish checklist.");
                rendered = TurkeyReviewReportHtml.Render(review, report.CreatedAt);
            }
            else
            {
                var table = await AuditTable.LoadAsync(db, report.AuditId, null, report.Language, cancellationToken)
                            ?? throw new InvalidOperationException("The audit no longer exists.");
                var userTests = await UserTestSummary.LoadAsync(db, report.AuditId, report.NameTesters, cancellationToken);
                rendered = AuditReportHtml.Render(table, report.Language, report.CreatedAt, report.InstallationUrl, brand, userTests);
            }

            var html = Encoding.UTF8.GetBytes(rendered.Html);
            htmlPath = await evidence.WriteAsync(EvidenceStore.AuditPathFor(report.AuditId, report.Id, "html"), html, cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ReportBuilder.PrintTimeout);
            byte[] pdf;
            await using (var context = await scanner.OpenReportContextAsync())
            {
                pdf = await ReportPdf.PrintAsync(context, rendered, report.Language, timeout.Token).WaitAsync(timeout.Token);
            }

            pdfPath = await evidence.WriteAsync(EvidenceStore.AuditPathFor(report.AuditId, report.Id, "pdf"), pdf, cancellationToken);
            await db.AuditReports
                .Where(r => r.Id == reportId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, ScanReportStatus.Ready)
                    .SetProperty(r => r.HtmlPath, htmlPath)
                    .SetProperty(r => r.PdfPath, pdfPath)
                    .SetProperty(r => r.HtmlBytes, html.LongLength)
                    .SetProperty(r => r.PdfBytes, pdf.LongLength)
                    .SetProperty(r => r.Error, (string?)null)
                    .SetProperty(r => r.FinishedAt, time.GetUtcNow()), CancellationToken.None);
            logger.LogInformation("Audit report {ReportId} of audit {AuditId} built", reportId, report.AuditId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Audit report {ReportId} of audit {AuditId} could not be built", reportId, report.AuditId);
            evidence.Delete(htmlPath);
            evidence.Delete(pdfPath);
            var message = exception.Message.Length > ScanReport.ErrorMaxLength
                ? exception.Message[..ScanReport.ErrorMaxLength]
                : exception.Message;
            await db.AuditReports
                .Where(r => r.Id == reportId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, ScanReportStatus.Failed)
                    .SetProperty(r => r.Error, message)
                    .SetProperty(r => r.FinishedAt, time.GetUtcNow()), CancellationToken.None);
        }
    }
}
