using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Sharing;

/// <summary>
/// Read-only links to a ready scan or audit report for people without an account: created, listed per project and
/// revoked here, opened at <c>/shared/&lt;secret&gt;</c> (see <see cref="SharedReportEndpoints"/>).
/// </summary>
public static class ReportShareEndpoints
{
    public static void MapReportShareEndpoints(this RouteGroupBuilder api)
    {
        var tagged = api.MapGroup("").WithTags("Report sharing");
        tagged.MapGet("/report-sharing", Settings)
            .WithSummary("Whether reports may be shared by link in this installation, and the links' lifetimes")
            .Produces<ReportSharingDto>();
        tagged.MapPost("/reports/{id:guid}/shares", (Guid id, CreateReportShareRequest? request, EqlioDbContext db,
                IOptions<ReportSharingOptions> options, TimeProvider time, PublicAddress publicAddress, HttpContext http, CancellationToken ct) =>
                CreateAsync(new ReportRef(id, SharedKind.Scan), request, db, options.Value, time, publicAddress, http, ct))
            .WithSummary("Create a read-only link to a ready scan report; the link is shown only in this answer")
            .Produces<CreatedReportShareDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        tagged.MapPost("/audit-reports/{reportId:guid}/shares", (Guid reportId, CreateReportShareRequest? request, EqlioDbContext db,
                IOptions<ReportSharingOptions> options, TimeProvider time, PublicAddress publicAddress, HttpContext http, CancellationToken ct) =>
                CreateAsync(new ReportRef(reportId, SharedKind.Audit), request, db, options.Value, time, publicAddress, http, ct))
            .WithSummary("Create a read-only link to a ready audit report; the link is shown only in this answer")
            .Produces<CreatedReportShareDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        tagged.MapPost("/projects/{id:guid}/audio-versions/{versionId:guid}/shares", (Guid id, Guid versionId, CreateReportShareRequest? request,
                EqlioDbContext db, IOptions<ReportSharingOptions> options, TimeProvider time, PublicAddress publicAddress, HttpContext http,
                CancellationToken ct) =>
                CreateAsync(new ReportRef(versionId, SharedKind.AudioVersion, id), request, db, options.Value, time, publicAddress, http, ct))
            .WithSummary("Create a read-only link to the listening page of a confirmed audio version; the link is shown only in this answer")
            .Produces<CreatedReportShareDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        tagged.MapGet("/projects/{id:guid}/report-shares", List)
            .WithSummary("The project's links to reports that are neither expired nor revoked, newest first")
            .Produces<ReportShareList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        tagged.MapDelete("/report-shares/{id:guid}", Revoke)
            .WithSummary("Revoke a link; from then on it answers 404")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static IResult Settings(IOptions<ReportSharingOptions> options) =>
        Results.Ok(new ReportSharingDto(options.Value.Enabled, ReportShare.DefaultDays, ReportShare.MaxDays));

    private enum SharedKind
    {
        Scan,
        Audit,
        AudioVersion,
    }

    /// <param name="ProjectId">For an audio version, the project in its address.</param>
    private sealed record ReportRef(Guid Id, SharedKind Kind, Guid? ProjectId = null);

    private static async Task<IResult> CreateAsync(
        ReportRef reportRef,
        CreateReportShareRequest? request,
        EqlioDbContext db,
        ReportSharingOptions options,
        TimeProvider time,
        PublicAddress publicAddress,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var report = reportRef.Kind switch
        {
            SharedKind.Audit => await db.AuditReports.AsNoTracking()
                .Where(r => r.Id == reportRef.Id)
                .Join(db.Audits, r => r.AuditId, a => a.Id, (r, a) => new { r.Status, a.ProjectId })
                .FirstOrDefaultAsync(cancellationToken),
            SharedKind.Scan => await db.ScanReports.AsNoTracking()
                .Where(r => r.Id == reportRef.Id)
                .Join(db.Scans, r => r.ScanId, s => s.Id, (r, s) => new { r.Status, s.ProjectId })
                .FirstOrDefaultAsync(cancellationToken),
            // A confirmed audio version counts as a ready report.
            _ => await db.AudioVersions.AsNoTracking()
                .Where(v => v.Id == reportRef.Id && v.ProjectId == reportRef.ProjectId)
                .Select(v => new { Status = v.Confirmed ? ScanReportStatus.Ready : ScanReportStatus.Pending, v.ProjectId })
                .FirstOrDefaultAsync(cancellationToken),
        };
        if (report is null)
        {
            return Results.NotFound();
        }

        if (!options.Enabled)
        {
            return Results.Conflict(new ErrorCodeDto("sharingDisabled"));
        }

        var days = request?.ExpiresInDays ?? ReportShare.DefaultDays;
        var errors = new Dictionary<string, string[]>();
        if (days is < 1 or > ReportShare.MaxDays)
        {
            errors["expiresInDays"] = [$"Choose from 1 to {ReportShare.MaxDays} days."];
        }

        var password = string.IsNullOrEmpty(request?.Password) ? null : request.Password;
        if (password is { Length: < ReportShare.PasswordMinLength or > ReportShare.PasswordMaxLength })
        {
            errors["password"] = [$"Use {ReportShare.PasswordMinLength} to {ReportShare.PasswordMaxLength} characters, or none."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (report.Status != ScanReportStatus.Ready)
        {
            return Results.Conflict(new ErrorCodeDto(reportRef.Kind == SharedKind.AudioVersion ? "notConfirmed" : "reportNotReady"));
        }

        var user = http.CurrentUser();
        var secret = ReportShare.NewSecret();
        var now = time.GetUtcNow();
        var share = new ReportShare
        {
            Id = Guid.CreateVersion7(),
            ProjectId = report.ProjectId,
            ScanReportId = reportRef.Kind == SharedKind.Scan ? reportRef.Id : null,
            AuditReportId = reportRef.Kind == SharedKind.Audit ? reportRef.Id : null,
            AudioVersionId = reportRef.Kind == SharedKind.AudioVersion ? reportRef.Id : null,
            Hash = ReportShare.HashSecret(secret),
            CreatedById = user.Id,
            CreatedByEmail = user.Email,
            CreatedAt = now,
            ExpiresAt = now.AddDays(days),
        };
        if (password is not null)
        {
            share.PasswordHash = new PasswordHasher<ReportShare>().HashPassword(share, password);
        }

        db.ReportShares.Add(share);
        var projectName = await db.Projects.Where(p => p.Id == report.ProjectId).Select(p => p.Name).FirstAsync(cancellationToken);
        db.Record(http, SecurityEventKind.ReportShareCreated,
            $"{projectName}: {reportRef.Kind switch { SharedKind.Audit => "audit report", SharedKind.Scan => "scan report", _ => "audio version" }}, until {share.ExpiresAt:yyyy-MM-dd}{(password is null ? string.Empty : ", with a password")}",
            projectId: report.ProjectId);
        await db.SaveChangesAsync(cancellationToken);

        var path = $"{SharedReportEndpoints.PathPrefix}/{secret}";
        var origin = ReportEndpoints.InstallationUrl(publicAddress, http.Request);
        var dto = (await QueryAsync(db, db.ReportShares.Where(s => s.Id == share.Id), cancellationToken)).Single();
        return Results.Created($"/api/report-shares/{share.Id}", new CreatedReportShareDto(dto, path, origin is null ? null : origin + path));
    }

    private static async Task<IResult> List(Guid id, EqlioDbContext db, IOptions<ReportSharingOptions> options, TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var now = time.GetUtcNow();
        var shares = db.ReportShares.Where(s => s.ProjectId == id && s.RevokedAt == null && s.ExpiresAt > now);
        return Results.Ok(new ReportShareList(options.Value.Enabled, await QueryAsync(db, shares, cancellationToken)));
    }

    private static async Task<IResult> Revoke(Guid id, EqlioDbContext db, TimeProvider time, HttpContext http, CancellationToken cancellationToken)
    {
        var share = await db.ReportShares.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (share is null)
        {
            return Results.NotFound();
        }

        if (share.RevokedAt is null)
        {
            share.RevokedAt = time.GetUtcNow();
            var projectName = await db.Projects.Where(p => p.Id == share.ProjectId).Select(p => p.Name).FirstAsync(cancellationToken);
            db.Record(http, SecurityEventKind.ReportShareRevoked, $"{projectName}: link created {share.CreatedAt:yyyy-MM-dd} by {share.CreatedByEmail}",
                projectId: share.ProjectId);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<List<ReportShareDto>> QueryAsync(EqlioDbContext db, IQueryable<ReportShare> shares, CancellationToken cancellationToken)
    {
        var rows = await shares.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                Share = s,
                Scan = db.ScanReports.Where(r => r.Id == s.ScanReportId)
                    .Join(db.Scans, r => r.ScanId, sc => sc.Id, (r, sc) => new { r.Language, r.CreatedAt, ScanId = sc.Id, sc.Url })
                    .FirstOrDefault(),
                Audit = db.AuditReports.Where(r => r.Id == s.AuditReportId)
                    .Join(db.Audits, r => r.AuditId, a => a.Id, (r, a) => new { r.Language, r.CreatedAt, r.Kind, AuditId = a.Id, a.Name })
                    .FirstOrDefault(),
                Audio = db.AudioVersions.Where(v => v.Id == s.AudioVersionId).Select(v => new { v.Id, v.Title, v.Language, v.UpdatedAt }).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new ReportShareDto(
            row.Share.Id,
            row.Share.ProjectId,
            row.Audio is not null ? "audioVersion" : row.Audit is null ? "scan" : row.Audit.Kind switch
            {
                AuditReportKind.Review => "review",
                AuditReportKind.Statement => "statement",
                AuditReportKind.Conformance => "conformance",
                _ => "audit",
            },
            (row.Share.ScanReportId ?? row.Share.AuditReportId ?? row.Share.AudioVersionId)!.Value,
            row.Scan?.ScanId,
            row.Audit?.AuditId,
            row.Scan?.Url ?? row.Audit?.Name ?? row.Audio?.Title ?? string.Empty,
            row.Scan?.Language ?? row.Audit?.Language ?? row.Audio?.Language ?? "en",
            row.Scan?.CreatedAt ?? row.Audit?.CreatedAt ?? row.Audio?.UpdatedAt ?? row.Share.CreatedAt,
            row.Share.CreatedByEmail,
            row.Share.CreatedAt,
            row.Share.ExpiresAt,
            row.Share.LastAccessedAt,
            row.Share.AccessCount,
            row.Share.PasswordHash is not null))];
    }
}

/// <param name="ExpiresInDays">Days until the link stops working: 1 to 365, 30 when left out.</param>
/// <param name="Password">A password asked for before the report is shown, 8 to 200 characters; none when left out or empty.</param>
public record CreateReportShareRequest(int? ExpiresInDays = null, string? Password = null);

/// <param name="Enabled">Off, no link can be created and existing links answer 404 (<c>ReportSharing__Enabled</c>).</param>
public record ReportSharingDto(bool Enabled, int DefaultDays, int MaxDays);

/// <param name="Path">The link's path, with the secret; shown only here.</param>
/// <param name="Url">The whole link, with the installation's address; null when that is unknown.</param>
public record CreatedReportShareDto(ReportShareDto Share, string Path, string? Url);

/// <param name="Enabled">Whether links can be created and opened in this installation.</param>
public record ReportShareList(bool Enabled, IReadOnlyList<ReportShareDto> Items);

/// <param name="Kind"><c>scan</c>, <c>audit</c> (results by criterion), <c>review</c>, <c>statement</c>, <c>conformance</c> or <c>audioVersion</c>.</param>
/// <param name="ReportId">The scan report, the audit report or the audio version shared.</param>
/// <param name="Title">The scanned address for a scan report, the audit's name for an audit report, the title for an audio version.</param>
/// <param name="Language">The report's language.</param>
/// <param name="ReportCreatedAt">When the report was asked for.</param>
/// <param name="CreatedBy">The e-mail address of the user who created the link, kept when the user is deleted.</param>
/// <param name="LastAccessedAt">When the report was last opened through the link, to the minute.</param>
/// <param name="AccessCount">How many times the report was opened through the link.</param>
/// <param name="HasPassword">The link asks for a password.</param>
public record ReportShareDto(
    Guid Id,
    Guid ProjectId,
    string Kind,
    Guid ReportId,
    Guid? ScanId,
    Guid? AuditId,
    string Title,
    string Language,
    DateTimeOffset ReportCreatedAt,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastAccessedAt,
    int AccessCount,
    bool HasPassword);
