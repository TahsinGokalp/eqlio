using Eqlio.Core.Accounts;

namespace Eqlio.Core.Teams;

/// <summary>
/// What a member may do in their team's projects. Inside those projects it takes the place of the installation role
/// (see <see cref="ProjectAccess"/>); it never reaches the installation's settings.
/// </summary>
public enum TeamRole
{
    /// <summary>Reads the team's projects; changes nothing.</summary>
    Viewer = 1,

    /// <summary>Also scans, works on issues and audits and builds reports in the team's projects.</summary>
    Member = 2,

    /// <summary>Also changes the settings of the team's projects and deletes their scans and audits.</summary>
    Manager = 3,
}

/// <summary>
/// A group of people inside the organisation (a department, a faculty) and the projects that belong to it. Teams are
/// not tenants: the installation and its settings are shared, and a team only limits who sees which projects.
/// </summary>
public class Team
{
    public const int NameMaxLength = 100;

    /// <summary>The database's unique index on the lowered name: names are unique regardless of case.</summary>
    public const string NameIndex = "IX_Teams_Name_Lower";

    public const int GroupMaxLength = SingleSignOnSettings.ClaimMaxLength;

    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>
    /// A value of the single sign-on role claim whose holders are made members at every sign-in, and taken out again
    /// when they no longer hold it; null when membership is only managed in Eqlio.
    /// </summary>
    public string? SingleSignOnGroup { get; set; }

    /// <summary>The role people get through <see cref="SingleSignOnGroup"/>.</summary>
    public TeamRole SingleSignOnRole { get; set; } = TeamRole.Member;

    public DateTimeOffset CreatedAt { get; set; }

    public List<TeamMember> Members { get; set; } = [];
}

/// <summary>A user's place in a team.</summary>
public class TeamMember
{
    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public TeamRole Role { get; set; } = TeamRole.Member;

    /// <summary>Whether the membership came from the single sign-on group, and goes when the user leaves it.</summary>
    public bool FromSingleSignOn { get; set; }

    public DateTimeOffset AddedAt { get; set; }
}
