namespace Eqlio.Core.Accounts;

/// <summary>
/// What a user may do. Each role includes everything the roles before it may do, so roles compare by their value.
/// The full table is in docs/roles.md.
/// </summary>
public enum UserRole
{
    /// <summary>Reads projects, scans, issues and audits; changes nothing but their own password and tokens.</summary>
    Viewer = 1,

    /// <summary>Also starts scans, changes issue status, asks the AI, builds reports and works on audits.</summary>
    Member = 2,

    /// <summary>Also manages projects, their settings and secrets, the installation's settings and invites users.</summary>
    Admin = 3,

    /// <summary>Also changes roles, disables and deletes users.</summary>
    Owner = 4,
}
