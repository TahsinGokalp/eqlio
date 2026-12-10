using Eqlio.Api.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Teams;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Teams;

/// <summary>What a route parameter names, and so which project an endpoint's request is about.</summary>
public enum ScopeKind
{
    Project,
    Scan,
    Issue,
    ScanReport,
    AuditReport,
    ReportShare,
    AltText,
    AiReviewFinding,
}

/// <summary>Endpoint metadata: see <see cref="ProjectScope.ChecksProjectRolesItself"/>.</summary>
public sealed record ChecksProjectRoles;

/// <summary>
/// Finds the project a request is about from its route, so that <see cref="RoleMiddleware"/> can check team access on
/// every endpoint in one place, before the endpoint reads anything: a project of a team the user is not in is answered
/// with 404, as if it did not exist, and inside a team's project the user's team role decides what they may do.
/// Endpoints whose route names nothing of a project (lists, settings) filter their own answers with
/// <see cref="ProjectAccess"/>.
/// </summary>
public static class ProjectScope
{
    // The first route parameter of these routes names a project or something that belongs to one. Every other
    // endpoint with a route parameter is listed in the tests as naming nothing of a project.
    private static readonly (string Prefix, string Parameter, ScopeKind Kind)[] Routes =
    [
        ("/api/projects/{id:", "id", ScopeKind.Project),
        ("/api/scans/{id:", "id", ScopeKind.Scan),
        ("/api/scans/{scanId:", "scanId", ScopeKind.Scan),
        ("/api/issues/{issueId:", "issueId", ScopeKind.Issue),
        ("/api/reports/{id:", "id", ScopeKind.ScanReport),
        ("/api/audit-reports/{reportId:", "reportId", ScopeKind.AuditReport),
        ("/api/report-shares/{id:", "id", ScopeKind.ReportShare),
        ("/api/alt-text/{id:", "id", ScopeKind.AltText),
        ("/api/ai-review/findings/{findingId:", "findingId", ScopeKind.AiReviewFinding),
    ];

    /// <summary>The route parameter that names the request's project, or null when the route names none.</summary>
    public static (string Parameter, ScopeKind Kind)? Of(Endpoint? endpoint)
    {
        if (endpoint is not RouteEndpoint route || route.RoutePattern.RawText is not { } pattern)
        {
            return null;
        }

        var normalized = pattern.StartsWith('/') ? pattern : "/" + pattern;
        foreach (var (prefix, parameter, kind) in Routes)
        {
            if (normalized.StartsWith(prefix, StringComparison.Ordinal))
            {
                return (parameter, kind);
            }
        }

        return null;
    }

    /// <summary>
    /// The team of the project the value names (null for a general project); <c>Found</c> is false when nothing
    /// with that id exists, which the endpoint then answers itself.
    /// </summary>
    public static async Task<(bool Found, Guid? TeamId)> TeamOfAsync(
        EqlioDbContext db, ScopeKind kind, string? value, CancellationToken cancellationToken)
    {
        IQueryable<Guid?>? teams = kind switch
        {
            ScopeKind.AiReviewFinding => long.TryParse(value, out var findingId)
                ? from finding in db.AiReviewFindings
                  join scan in db.Scans on finding.ScanId equals scan.Id
                  join project in db.Projects on scan.ProjectId equals project.Id
                  where finding.Id == findingId
                  select project.TeamId
                : null,
            ScopeKind.Issue => long.TryParse(value, out var issueId)
                ? from issue in db.Issues
                  join project in db.Projects on issue.ProjectId equals project.Id
                  where issue.Id == issueId
                  select project.TeamId
                : null,
            _ when !Guid.TryParse(value, out var id) => null,
            ScopeKind.Project => db.Projects.Where(p => p.Id == Guid.Parse(value!)).Select(p => p.TeamId),
            ScopeKind.Scan => TeamOfScan(db, Guid.Parse(value!)),
            ScopeKind.ScanReport => from report in db.ScanReports
                                    join scan in db.Scans on report.ScanId equals scan.Id
                                    join project in db.Projects on scan.ProjectId equals project.Id
                                    where report.Id == Guid.Parse(value!)
                                    select project.TeamId,
            ScopeKind.AuditReport => from report in db.AuditReports
                                     join audit in db.Audits on report.AuditId equals audit.Id
                                     join project in db.Projects on audit.ProjectId equals project.Id
                                     where report.Id == Guid.Parse(value!)
                                     select project.TeamId,
            ScopeKind.ReportShare => from share in db.ReportShares
                                     join project in db.Projects on share.ProjectId equals project.Id
                                     where share.Id == Guid.Parse(value!)
                                     select project.TeamId,
            ScopeKind.AltText => from suggestion in db.AltTextSuggestions
                                 join scan in db.Scans on suggestion.ScanId equals scan.Id
                                 join project in db.Projects on scan.ProjectId equals project.Id
                                 where suggestion.Id == Guid.Parse(value!)
                                 select project.TeamId,
            _ => null,
        };
        if (teams is null)
        {
            return (false, null);
        }

        var found = await teams.Select(team => new { Team = team }).FirstOrDefaultAsync(cancellationToken);
        return found is null ? (false, null) : (true, found.Team);
    }

    private static IQueryable<Guid?> TeamOfScan(EqlioDbContext db, Guid id) =>
        from scan in db.Scans
        join project in db.Projects on scan.ProjectId equals project.Id
        where scan.Id == id
        select project.TeamId;

    /// <summary>
    /// Marks an endpoint whose request names projects in its body and that checks the user's role in each of them
    /// itself. The first check then lets through anyone whose role reaches the endpoint's in the installation or in one
    /// of their teams.
    /// </summary>
    public static TBuilder ChecksProjectRolesItself<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new ChecksProjectRoles());

    /// <summary>The signed-in user's project access, read once per request.</summary>
    public static async Task<ProjectAccess> ProjectAccessAsync(this HttpContext context)
    {
        if (context.Items[typeof(ProjectAccess)] is ProjectAccess access)
        {
            return access;
        }

        var user = context.CurrentUser();
        var db = context.RequestServices.GetRequiredService<EqlioDbContext>();
        access = await ProjectAccess.ForAsync(db, user.Id, user.InstallationRole, context.RequestAborted);
        context.Items[typeof(ProjectAccess)] = access;
        return access;
    }

    /// <summary>The answer for a project the user may not see: the same as for one that does not exist.</summary>
    public static IResult Hidden() => Results.NotFound();
}
