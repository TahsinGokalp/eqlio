# Teams

Teams split one organisation's projects between its departments, for example the faculties of a university, each with its own sites. A team has a name, members and projects. Teams are not separate organisations: the installation, its users and its settings are shared, and a team only decides who sees which projects and what they may do in them.

Owners and administrators manage teams under **Settings → Teams**.

## Who sees what

- A project belongs to one team or to none. A project without a team is **general**.
- Owners and administrators see every project, as before.
- Everyone else sees the general projects and the projects of their own teams. A project of another team does not exist for them: every address that names it, or a scan, issue, report, audit, shared link or alternative-text suggestion of it, answers `404` as for something that was never there.
- Lists and searches leave other teams' projects out: the project and scan lists, issue lists and their exports, bulk issue changes, the people an issue can be given to, issue e-mails and the weekly digest. An API token does what its user may do at the time of each request, so the same applies to it.

## Team roles

Each member has one role in the team. Inside the team's projects the team role takes the place of the installation role:

| Team role | In the team's projects |
|---|---|
| Viewer | Reads everything, changes nothing, as an installation viewer. |
| Member | Scans, works on issues, audits and reports, as an installation member. |
| Manager | Also changes the projects' settings, user flows, schedule, alerts, webhooks and issue tracker, and deletes their scans and audits, as an installation administrator. |

So an installation member who is a viewer in a team only reads that team's projects, and an installation viewer who manages a team may change its projects' settings. In general projects the installation role decides, as before. A team role never reaches the installation's settings (AI providers, mail server, single sign-on, users, storage, audit log): those stay with administrators and owners.

Creating projects, moving a project to another team or making it general, and creating teams and adding people to them are for owners and administrators only. A team manager may change their team's projects, but not take them out of the team.

The role is read from the database on every request: taking someone out of a team, or changing their team role, takes effect with their next request.

## Managing teams

- **Create and rename.** A team's name is unique whatever the case, up to 100 characters.
- **Members.** Add any user with a role, change the role or take them out. A user may be in several teams.
- **Projects.** Choose the team on the project's settings page. Leaving the field out of an API request keeps the project's team; `none` makes it general.
- **Delete.** Only a team without projects can be deleted: move or delete its projects first. Otherwise they would become general and every user would see them.
- Issues assigned to someone who can no longer work on the project (they left the team, their team role became viewer, the project moved to another team, or an administrator became a member) become unassigned, and the issue's activity says so.
- Every change is written to the audit log ([audit-log.md](audit-log.md)).

## Single sign-on groups

When single sign-on takes roles from a claim ([single-sign-on.md](single-sign-on.md#role-mapping)) a SAML attribute ([saml.md](saml.md#role-mapping-and-teams)) or LDAP groups ([ldap.md](ldap.md#role-mapping-and-teams)), a team can name one value of that claim and the team role it gives. At every sign-in the user joins each team whose value they hold, and leaves the teams they joined that way whose value they no longer hold. Memberships added by hand in Eqlio are kept as they are, and setting a membership by hand keeps it when the user leaves the group.

## Overview

The **Teams** page shows, for owners and administrators, each team and the general projects with their number of projects, the average and lowest score of those that have one, and their open issues by severity.

## Upgrading

Teams arrive empty. Every existing project stays general, so nobody sees less or more than before until an administrator creates a team and moves projects into it (`Teams` migration adds tables and a column only).

## API

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/api/teams` | Teams with members and project counts |
| `POST` | `/api/teams` | Create a team: `name`, optional `singleSignOnGroup` and `singleSignOnRole` |
| `PUT` | `/api/teams/{teamId}` | Change the same fields |
| `DELETE` | `/api/teams/{teamId}` | Delete a team without projects (`409 teamHasProjects` otherwise) |
| `PUT` | `/api/teams/{teamId}/members/{userId}` | Add a member or change their role: `{ "role": "manager" \| "member" \| "viewer" }` |
| `DELETE` | `/api/teams/{teamId}/members/{userId}` | Take a member out |
| `GET` | `/api/teams/overview` | Scores and open issues by team |

Projects carry `team` (`id` and `name`, empty for a general project) and `role`, the signed-in user's role in that project. `GET /api/issues/assignees?project=<id>` lists only the people who may work on that project's issues.
