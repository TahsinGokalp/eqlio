using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Teams;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Eqlio.Api.Teams;

/// <summary>
/// Teams inside the organisation: who is in which team with which role, and an overview of the teams' projects.
/// Only owners and administrators manage teams; the team a project belongs to is set on the project.
/// </summary>
public static class TeamEndpoints
{
    public const int MaxTeams = 500;

    public static void MapTeamEndpoints(this RouteGroupBuilder api)
    {
        var teams = api.MapGroup("/teams").WithTags("Teams").RequireRole(UserRole.Admin);

        teams.MapGet("", List)
            .WithSummary("Every team by name with its members, its number of projects and its single sign-on group")
            .Produces<IReadOnlyList<TeamDto>>();
        teams.MapPost("", Create)
            .WithSummary("Create a team; its name must not be taken by another team, whatever the case")
            .Produces<TeamDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        teams.MapGet("/overview", Overview)
            .WithSummary("Each team's projects, average score and open issues by severity, and the same for the general projects")
            .Produces<TeamOverviewDto>();
        teams.MapPut("/{teamId:guid}", Update)
            .WithSummary("Rename a team or change its single sign-on group and the role that group gives")
            .Produces<TeamDto>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        teams.MapDelete("/{teamId:guid}", Delete)
            .WithSummary("Delete a team that has no projects; move or delete its projects first")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        teams.MapPut("/{teamId:guid}/members/{userId:guid}", SetMember)
            .WithSummary("Add a user to a team, or change their role in it: manager, member or viewer")
            .Produces<TeamDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        teams.MapDelete("/{teamId:guid}/members/{userId:guid}", RemoveMember)
            .WithSummary("Take a user out of a team")
            .Produces<TeamDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(EqlioDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(await LoadAsync(db, null, cancellationToken));

    private static async Task<IResult> Create(TeamRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.Teams.CountAsync(cancellationToken) >= MaxTeams)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [$"An installation has at most {MaxTeams} teams."] });
        }

        if (await NameTakenAsync(db, valid.Name, null, cancellationToken))
        {
            return NameTaken();
        }

        var team = new Team
        {
            Id = Guid.CreateVersion7(),
            Name = valid.Name,
            SingleSignOnGroup = valid.Group,
            SingleSignOnRole = valid.GroupRole,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Teams.Add(team);
        db.Record(context, SecurityEventKind.TeamCreated, team.Name, recordType: "team", recordId: team.Id.ToString(),
            changes: (null, AuditChanges.Snapshot(AuditFields(team))));
        if (!await TrySaveAsync(db, cancellationToken))
        {
            return NameTaken();
        }

        return Results.Created($"/api/teams/{team.Id}", (await LoadAsync(db, team.Id, cancellationToken)).Single());
    }

    private static async Task<IResult> Update(
        Guid teamId, TeamRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Results.NotFound();
        }

        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (await NameTakenAsync(db, valid.Name, teamId, cancellationToken))
        {
            return NameTaken();
        }

        var before = AuditFields(team);
        team.Name = valid.Name;
        team.SingleSignOnGroup = valid.Group;
        team.SingleSignOnRole = valid.GroupRole;
        var changes = AuditChanges.Compare(before, AuditFields(team));
        if (changes.Before is not null || changes.After is not null)
        {
            db.Record(context, SecurityEventKind.TeamChanged, team.Name, recordType: "team", recordId: team.Id.ToString(), changes: changes);
        }

        if (!await TrySaveAsync(db, cancellationToken))
        {
            return NameTaken();
        }

        return Results.Ok((await LoadAsync(db, teamId, cancellationToken)).Single());
    }

    /// <summary>
    /// Deletes a team without projects. A team with projects is not deleted, because its projects would become
    /// general and every user would see them.
    /// </summary>
    private static async Task<IResult> Delete(Guid teamId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        if (team is null)
        {
            return Results.NotFound();
        }

        if (await db.Projects.AnyAsync(p => p.TeamId == teamId, cancellationToken))
        {
            return Results.Conflict(new ErrorCodeDto("teamHasProjects"));
        }

        db.Teams.Remove(team);
        db.Record(context, SecurityEventKind.TeamDeleted, team.Name, recordType: "team", recordId: team.Id.ToString(),
            changes: (AuditChanges.Snapshot(AuditFields(team)), null));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException failure) when (failure.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // A project was moved into the team meanwhile.
            return Results.Conflict(new ErrorCodeDto("teamHasProjects"));
        }

        return Results.NoContent();
    }

    private static async Task<IResult> SetMember(
        Guid teamId, Guid userId, TeamMemberRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryParseRole(request.Role, out var role))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Choose manager, member or viewer."] });
        }

        var team = await db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (team is null || user is null)
        {
            return Results.NotFound();
        }

        var member = await db.TeamMembers.FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, cancellationToken);
        var before = member is null ? null : RoleName(member.Role);
        if (member is null)
        {
            member = new TeamMember { TeamId = teamId, UserId = userId, AddedAt = DateTimeOffset.UtcNow };
            db.TeamMembers.Add(member);
        }

        // Set by hand, the membership stays when the user leaves the single sign-on group.
        member.FromSingleSignOn = false;
        member.Role = role;
        if (before != RoleName(role))
        {
            db.Record(context, SecurityEventKind.TeamMembershipChanged, $"{team.Name}: {before ?? "—"} → {RoleName(role)}", user,
                recordType: "team", recordId: team.Id.ToString());
        }

        await db.SaveChangesAsync(cancellationToken);
        await IssueAssignments.ReleaseWithoutAccessAsync(db, userId, null, context.CurrentUser().Id, DateTimeOffset.UtcNow, cancellationToken);
        return Results.Ok((await LoadAsync(db, teamId, cancellationToken)).Single());
    }

    private static async Task<IResult> RemoveMember(
        Guid teamId, Guid userId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var team = await db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken);
        var member = await db.TeamMembers.FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, cancellationToken);
        if (team is null || member is null)
        {
            return Results.NotFound();
        }

        var user = await db.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        db.TeamMembers.Remove(member);
        db.Record(context, SecurityEventKind.TeamMembershipChanged, $"{team.Name}: {RoleName(member.Role)} → —", user,
            recordType: "team", recordId: team.Id.ToString());
        await db.SaveChangesAsync(cancellationToken);
        await IssueAssignments.ReleaseWithoutAccessAsync(db, userId, null, context.CurrentUser().Id, DateTimeOffset.UtcNow, cancellationToken);
        return Results.Ok((await LoadAsync(db, teamId, cancellationToken)).Single());
    }

    /// <summary>
    /// For each team, and for the general projects: how many projects, their average score and their open issues
    /// by severity. Only owners and administrators see it, as they see every project.
    /// </summary>
    private static async Task<IResult> Overview(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var teams = await db.Teams.AsNoTracking().OrderBy(t => t.Name).Select(t => new { t.Id, t.Name }).ToListAsync(cancellationToken);
        var projects = await db.Projects.AsNoTracking().Select(p => new { p.Id, p.TeamId }).ToListAsync(cancellationToken);
        var open = await (from issue in db.Issues.AsNoTracking()
                          join project in db.Projects on issue.ProjectId equals project.Id
                          where issue.Status == IssueStatus.Open && issue.Kind == ScanIssueKind.Violation
                          group issue by new { project.TeamId, issue.Impact } into grouped
                          select new { grouped.Key.TeamId, grouped.Key.Impact, Count = grouped.Count() })
            .ToListAsync(cancellationToken);
        var scores = new Dictionary<Guid, int?>();
        foreach (var project in projects)
        {
            scores[project.Id] = (await ScoreQuery.ForProjectAsync(db, project.Id, cancellationToken))?.Value;
        }

        TeamOverviewRow Row(Guid? teamId, string? name)
        {
            var mine = projects.Where(p => p.TeamId == teamId).ToList();
            var scored = mine.Select(p => scores[p.Id]).OfType<int>().ToList();
            int Count(string impact) => open.Where(o => o.TeamId == teamId && o.Impact == impact).Sum(o => o.Count);
            return new TeamOverviewRow(
                teamId,
                name,
                mine.Count,
                scored.Count,
                scored.Count == 0 ? null : (int)Math.Round(scored.Average(), MidpointRounding.AwayFromZero),
                scored.Count == 0 ? null : scored.Min(),
                new SeverityCounts(Count("critical"), Count("serious"), Count("moderate"), Count("minor")),
                open.Where(o => o.TeamId == teamId).Sum(o => o.Count));
        }

        return Results.Ok(new TeamOverviewDto(
            [.. teams.Select(team => Row(team.Id, team.Name))],
            Row(null, null)));
    }

    /// <summary>The teams (or the one team) as the API gives them.</summary>
    private static async Task<List<TeamDto>> LoadAsync(EqlioDbContext db, Guid? only, CancellationToken cancellationToken)
    {
        var teams = await db.Teams.AsNoTracking()
            .Where(t => only == null || t.Id == only)
            .OrderBy(t => t.Name)
            .Select(t => new
            {
                Team = t,
                Projects = db.Projects.Count(p => p.TeamId == t.Id),
                Members = (from member in db.TeamMembers
                           join user in db.Users on member.UserId equals user.Id
                           where member.TeamId == t.Id
                           orderby user.Email
                           select new TeamMemberDto(user.Id, user.Email ?? string.Empty, member.Role, member.FromSingleSignOn, user.DisabledAt != null))
                    .ToList(),
            })
            .ToListAsync(cancellationToken);
        return [.. teams.Select(row => new TeamDto(
            row.Team.Id, row.Team.Name, row.Team.SingleSignOnGroup, row.Team.SingleSignOnRole, row.Projects, row.Members, row.Team.CreatedAt))];
    }

    private static Task<bool> NameTakenAsync(EqlioDbContext db, string name, Guid? except, CancellationToken cancellationToken) =>
        db.Teams.AnyAsync(t => t.Id != except && t.Name.ToLower() == name.ToLower(), cancellationToken);

    private static async Task<bool> TrySaveAsync(EqlioDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException failure) when (failure.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: Team.NameIndex,
        })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static IResult NameTaken() => Results.Conflict(new ErrorCodeDto("teamNameTaken"));

    private static object AuditFields(Team team) => new { team.Name, team.SingleSignOnGroup, team.SingleSignOnRole };

    public static bool TryParseRole(string? value, out TeamRole role) =>
        Enum.TryParse(value?.Trim(), ignoreCase: true, out role) && Enum.IsDefined(role);

    public static string RoleName(TeamRole role) => role.ToString().ToLowerInvariant();
}

/// <param name="Name">Up to 100 characters, unique whatever the case.</param>
/// <param name="SingleSignOnGroup">A value of the single sign-on role claim whose holders join the team at sign-in; empty for none.</param>
/// <param name="SingleSignOnRole">The team role the group gives: manager, member (the default) or viewer.</param>
public record TeamRequest(string? Name, string? SingleSignOnGroup = null, string? SingleSignOnRole = null)
{
    public sealed record Valid(string Name, string? Group, TeamRole GroupRole);

    public bool TryValidate(out Valid valid, out Dictionary<string, string[]> errors)
    {
        errors = [];
        valid = null!;
        var name = Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["name"] = ["Enter a name."];
        }
        else if (name.Length > Team.NameMaxLength)
        {
            errors["name"] = [$"Use at most {Team.NameMaxLength} characters."];
        }

        var group = string.IsNullOrWhiteSpace(SingleSignOnGroup) ? null : SingleSignOnGroup.Trim();
        if (group is { Length: > Team.GroupMaxLength })
        {
            errors["singleSignOnGroup"] = [$"Use at most {Team.GroupMaxLength} characters."];
        }

        var role = TeamRole.Member;
        if (SingleSignOnRole is not null && !TeamEndpoints.TryParseRole(SingleSignOnRole, out role))
        {
            errors["singleSignOnRole"] = ["Choose manager, member or viewer."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(name, group, role);
        return true;
    }
}

/// <param name="Role">manager, member or viewer.</param>
public record TeamMemberRequest(string? Role);

/// <param name="Projects">How many projects belong to the team.</param>
/// <param name="SingleSignOnGroup">The single sign-on group whose holders join the team at sign-in; empty for none.</param>
public record TeamDto(
    Guid Id, string Name, string? SingleSignOnGroup, TeamRole SingleSignOnRole, int Projects, IReadOnlyList<TeamMemberDto> Members, DateTimeOffset CreatedAt);

/// <param name="FromSingleSignOn">The membership came from the single sign-on group and goes when the user leaves it.</param>
/// <param name="Disabled">The user's account is disabled.</param>
public record TeamMemberDto(Guid UserId, string Email, TeamRole Role, bool FromSingleSignOn, bool Disabled);

/// <param name="General">The projects without a team.</param>
public record TeamOverviewDto(IReadOnlyList<TeamOverviewRow> Teams, TeamOverviewRow General);

/// <param name="TeamId">Empty for the general projects.</param>
/// <param name="ScoredProjects">The projects that have a score, which the average and lowest score are taken from.</param>
/// <param name="AverageScore">The average of the projects' scores, rounded; empty when none has a score.</param>
/// <param name="OpenIssues">Open issues of the projects by severity; <c>OpenTotal</c> also counts those without one.</param>
public record TeamOverviewRow(
    Guid? TeamId, string? Name, int Projects, int ScoredProjects, int? AverageScore, int? LowestScore, SeverityCounts OpenIssues, int OpenTotal);
