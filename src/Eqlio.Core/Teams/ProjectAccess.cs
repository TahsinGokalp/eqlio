using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Teams;

/// <summary>
/// Which projects a user may see and what they may do in each. Owners and administrators see every project with
/// their own role. Everyone else sees the projects without a team ("general" projects) with their installation role,
/// and the projects of their teams with their role in that team; other teams' projects do not exist for them.
/// </summary>
public sealed class ProjectAccess
{
    private ProjectAccess(UserRole role, IReadOnlyDictionary<Guid, TeamRole> teams)
    {
        Role = role;
        Teams = teams;
    }

    /// <summary>The user's installation role.</summary>
    public UserRole Role { get; }

    /// <summary>The user's teams with their role in each.</summary>
    public IReadOnlyDictionary<Guid, TeamRole> Teams { get; }

    /// <summary>Whether the user sees every project: owners and administrators.</summary>
    public bool SeesAll => SeesEverything(Role);

    /// <summary>Access for someone who sees everything, for work that is not done for a person.</summary>
    public static ProjectAccess Everything { get; } = new(UserRole.Owner, new Dictionary<Guid, TeamRole>());

    public static bool SeesEverything(UserRole role) => role >= UserRole.Admin;

    public static async Task<ProjectAccess> ForAsync(EqlioDbContext db, Guid userId, UserRole role, CancellationToken cancellationToken)
    {
        if (SeesEverything(role))
        {
            return new ProjectAccess(role, new Dictionary<Guid, TeamRole>());
        }

        var teams = await db.TeamMembers.AsNoTracking()
            .Where(member => member.UserId == userId)
            .ToDictionaryAsync(member => member.TeamId, member => member.Role, cancellationToken);
        return new ProjectAccess(role, teams);
    }

    /// <summary>
    /// What the user may do in a project of <paramref name="teamId"/> (null for a general project); null when they
    /// may not see it at all.
    /// </summary>
    public UserRole? RoleIn(Guid? teamId) =>
        SeesAll || teamId is null ? Role
        : Teams.TryGetValue(teamId.Value, out var teamRole) ? ToUserRole(teamRole)
        : null;

    public bool CanSee(Guid? teamId) => RoleIn(teamId) is not null;

    /// <summary>The installation role a team role stands for inside the team's projects.</summary>
    public static UserRole ToUserRole(TeamRole role) => role switch
    {
        TeamRole.Manager => UserRole.Admin,
        TeamRole.Member => UserRole.Member,
        _ => UserRole.Viewer,
    };

    /// <summary>The projects the user may see.</summary>
    public IQueryable<Project> Filter(IQueryable<Project> projects)
    {
        if (SeesAll)
        {
            return projects;
        }

        var teams = Teams.Keys.ToList();
        return projects.Where(project => project.TeamId == null || teams.Contains(project.TeamId.Value));
    }

    /// <summary>The ids of the projects the user may see.</summary>
    public IQueryable<Guid> ProjectIds(EqlioDbContext db) => Filter(db.Projects).Select(project => project.Id);

    /// <summary>
    /// The users who may see a project of <paramref name="teamId"/> with at least <paramref name="minimum"/>, among
    /// active accounts: owners and administrators, and for a general project everyone with that installation role,
    /// for a team's project its members with that team role.
    /// </summary>
    public static IQueryable<EqlioUser> UsersWhoCan(EqlioDbContext db, Guid? teamId, UserRole minimum)
    {
        // Roles are stored as text, so they are compared as sets rather than with >=.
        var roles = Enum.GetValues<UserRole>().Where(role => role >= minimum).ToList();
        var active = db.Users.Where(u => u.DisabledAt == null);
        if (teamId is null)
        {
            return active.Where(u => roles.Contains(u.Role));
        }

        var team = teamId.Value;
        var teamRoles = Enum.GetValues<TeamRole>().Where(role => ToUserRole(role) >= minimum).ToList();
        return active.Where(u => u.Role == UserRole.Admin || u.Role == UserRole.Owner
            || db.TeamMembers.Any(m => m.TeamId == team && m.UserId == u.Id && teamRoles.Contains(m.Role)));
    }
}
