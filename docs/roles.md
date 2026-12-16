# Roles

Every user of an installation has one of four roles. Each role may do everything the roles before it may do.

| Role | What it adds |
|---|---|
| Viewer | Reads projects, scans, pages, the documents they link to and the media they show, issues with their comments, reports, audits, statements, conformance reports and rules. Changes nothing except their own password, notification settings (including the weekly digest), API tokens and conversations with the [assistant](assistant.md), whose questions they may ask; cannot comment and is not given issues. Does not see the installation's settings or any stored secret. |
| Member | Starts and cancels scans, runs user flows, changes the status of issues, assigns issues, opens them in the project's issue tracker, comments on them and changes or deletes their own comments, asks the AI for explanations, fixes, alternative-text suggestions, scan summaries and AI reviews, reviews the alternative-text suggestions and the AI review's findings (dismissing them or recording them as issues), builds, deletes and shares reports by link and revokes shared links, makes, corrects, shares and deletes audio versions of documents and asks for their server-made audio, makes, changes and deletes the content pages that QR codes on printed material open, and works on audits: samples, checklist results, evidence, guided tests, the workspace's test steps, findings and assignments, confirming another person's results, retest rounds and audit templates, assistive technology and user test sessions, the Turkish review, statements, conformance reports and locking. |
| Admin | Sees every project, whatever its team, and manages teams; changes and deletes anyone's comments; creates, changes and deletes projects with their toolbar, schedule, sign-in details, user flows, alerts, webhooks and issue tracker connection; deletes scans and audits; changes the AI providers, the mail server, the panel colour and the reports' name and logo; invites users with any role but owner; reads the audit log and sets how long it is kept. |
| Owner | Changes roles, disables, enables and deletes users, invites owners, and sets up single sign-on. |

Projects can also belong to teams. Owners and administrators see every project; everyone else sees the projects without a team and those of their own teams, and inside a team's project their role in the team takes the place of their role in the installation ([teams.md](teams.md)).

The first user, created by first-run setup, is an owner. Accounts that existed before roles were added became owners when the installation was upgraded, so nobody lost a right they had.

## How it is checked

- The server checks the role on every request to the API, before it reads anything of the request; the interface only hides what a role cannot use. A request the role does not allow gets `403` with the problem code `role`.
- The role is read from the database on each request. A changed role, a disabled account or a deleted user takes effect with the next request, in every session and for every API token.
- An endpoint that does not name a role is open to viewers for reading (`GET`, `HEAD`) and to members for anything else. Endpoints for settings, secrets and users name a higher role. A test compares every endpoint of the API with the table below, and another sends a request as each role to every endpoint.
- When the request names a project, or a scan, issue, report, audit report, shared link, alternative-text suggestion or AI review finding of one, the same check finds the project first. A project of a team the user is not in is answered with `404`, as if it did not exist; inside a team's project the user's team role is the role checked against the table ([teams.md](teams.md#team-roles)). A test sends a request to every such endpoint about another team's project and expects `404`, and another fails when a new endpoint names something the check does not know.
- Endpoints that list or search across projects leave out the projects the user does not see. A bulk change of issues treats another team's issues as unknown and checks the user's role in each project it touches.
- API tokens have no role of their own: a request signed with a token may do what the token's user may do at that moment, and a read-only token only reads. A viewer's tokens are read-only, unless the viewer is a member or manager of a team.
- Signing out and changing the password work for every role. Tokens are managed from a session only, as before.

## Users

Administrators and owners find the users under **Users** in the settings.

- **Invite.** An invitation creates the account with its role and a link that works once, for seven days, for choosing a password. When a mail server is set, the link is sent by e-mail in the inviter's interface language; otherwise, or when sending fails, it is shown once to the person inviting, who passes it on. The secret is in the part of the link after `#`, so it never reaches a server's access log. Only a hash of it is stored. A new invitation for the same user replaces the old link. An invited user cannot sign in until they have chosen a password, or signed in through the organisation's identity provider with the invited address ([single-sign-on.md](single-sign-on.md)).
- **Change role, disable, delete.** Owners only. A disabled user cannot sign in, and their sessions and tokens are refused at once; enabling them again restores both. Issues assigned to a user who is disabled or deleted become unassigned, and each issue's activity records it; enabling the user again does not give them back. Deleting a user deletes their tokens; what they recorded (issue changes, comments, audit results) stays without their name.
- **The last owner.** The installation always keeps at least one owner who can sign in: the last such owner cannot be given another role, disabled or deleted. Make another user an owner first. An invited owner who has not chosen a password does not count.

## Audit log

Sign-ins and important changes are recorded in the audit log with who made them, when and from which address: invitations and accepted invitations, role changes, disabling, enabling and deleting users, changes to stored secrets, API tokens, projects and their settings, locked audits and deleted data. The log never holds a secret. Administrators and owners read the latest entries on the users page and the whole log, with filters and a CSV download, under **Audit log** ([audit-log.md](audit-log.md)).

## Permission table

Every endpoint that needs a signed-in user, with the lowest role that may use it. Setup, sign-in (with a password or single sign-on), the session state, the panel colour, accepting an invitation and turning the weekly digest off by the link in a digest need no session.

### Projects

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/projects` | Viewer |
| `POST` | `/api/projects` | Admin |
| `DELETE` | `/api/projects/{id:guid}` | Admin |
| `GET` | `/api/projects/{id:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}` | Admin |
| `DELETE` | `/api/projects/{id:guid}/authentication` | Admin |
| `GET` | `/api/projects/{id:guid}/authentication` | Admin |
| `PUT` | `/api/projects/{id:guid}/authentication` | Admin |
| `GET` | `/api/projects/{id:guid}/audio-versions` | Viewer |
| `POST` | `/api/projects/{id:guid}/audio-versions` | Member |
| `POST` | `/api/projects/{id:guid}/audio-versions/text` | Member |
| `DELETE` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}` | Member |
| `DELETE` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/audio` | Member |
| `POST` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/audio` | Member |
| `GET` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/audio/{unit:int}` | Viewer |
| `GET` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/export` | Viewer |
| `GET` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/page` | Viewer |
| `GET` | `/api/projects/{id:guid}/contrast-colors` | Viewer |
| `GET` | `/api/projects/{id:guid}/content-pages` | Viewer |
| `POST` | `/api/projects/{id:guid}/content-pages` | Member |
| `DELETE` | `/api/projects/{id:guid}/content-pages/{pageId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/content-pages/{pageId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/content-pages/{pageId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/content-pages/{pageId:guid}/qr` | Viewer |
| `DELETE` | `/api/projects/{id:guid}/report-logo` | Admin |
| `GET` | `/api/projects/{id:guid}/report-logo` | Viewer |
| `PUT` | `/api/projects/{id:guid}/report-logo` | Admin |
| `PUT` | `/api/projects/{id:guid}/retention` | Admin |
| `GET` | `/api/projects/{id:guid}/flows` | Viewer |
| `POST` | `/api/projects/{id:guid}/flows` | Admin |
| `DELETE` | `/api/projects/{id:guid}/flows/{flowId:guid}` | Admin |
| `GET` | `/api/projects/{id:guid}/flows/{flowId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/flows/{flowId:guid}` | Admin |
| `POST` | `/api/projects/{id:guid}/flows/{flowId:guid}/run` | Member |
| `DELETE` | `/api/projects/{id:guid}/scans` | Admin |
| `GET` | `/api/projects/{id:guid}/scans` | Viewer |
| `POST` | `/api/projects/{id:guid}/scans` | Member |
| `PUT` | `/api/projects/{id:guid}/schedule` | Admin |
| `GET` | `/api/projects/{id:guid}/sign-language` | Viewer |
| `POST` | `/api/projects/{id:guid}/sign-language` | Member |
| `DELETE` | `/api/projects/{id:guid}/sign-language/{videoId:guid}` | Member |
| `PUT` | `/api/projects/{id:guid}/sign-language/{videoId:guid}` | Member |
| `POST` | `/api/projects/{id:guid}/sign-language/{videoId:guid}/bindings` | Member |
| `DELETE` | `/api/projects/{id:guid}/sign-language/{videoId:guid}/bindings/{bindingId:long}` | Member |
| `PUT` | `/api/projects/{id:guid}/toolbar` | Admin |
| `GET` | `/api/projects/{id:guid}/trend` | Viewer |

### Scans and reports

| Method | Endpoint | Lowest role |
|---|---|---|
| `DELETE` | `/api/reports/{id:guid}` | Member |
| `GET` | `/api/reports/{id:guid}` | Viewer |
| `GET` | `/api/reports/{id:guid}/html` | Viewer |
| `GET` | `/api/reports/{id:guid}/pdf` | Viewer |
| `GET` | `/api/scans` | Viewer |
| `DELETE` | `/api/scans/{id:guid}` | Admin |
| `GET` | `/api/scans/{id:guid}` | Viewer |
| `POST` | `/api/scans/{id:guid}/cancel` | Member |
| `GET` | `/api/scans/{id:guid}/findings` | Viewer |
| `GET` | `/api/scans/{id:guid}/flow-steps/{position:int}/screenshot` | Viewer |
| `GET` | `/api/scans/{id:guid}/pages` | Viewer |
| `GET` | `/api/scans/{id:guid}/pages/{pageId:long}` | Viewer |
| `GET` | `/api/scans/{id:guid}/pages/{pageId:long}/keyboard` | Viewer |
| `GET` | `/api/scans/{id:guid}/pages/{pageId:long}/keyboard/screenshot` | Viewer |
| `GET` | `/api/scans/{id:guid}/pages/{pageId:long}/screenshot` | Viewer |
| `GET` | `/api/scans/{id:guid}/reports` | Viewer |
| `POST` | `/api/scans/{id:guid}/reports` | Member |
| `GET` | `/api/scans/{id:guid}/rule-groups` | Viewer |

### Shared report links

The shared page itself (`/shared/<secret>`) needs no session and opens only its report ([reports.md](reports.md#sharing-by-link)) or audio version ([audio-versions.md](audio-versions.md#sharing-and-exporting)). A content page (`/c/<name>`) is public too and needs no session ([content-pages.md](content-pages.md)).

| Method | Endpoint | Lowest role |
|---|---|---|
| `POST` | `/api/audit-reports/{reportId:guid}/shares` | Member |
| `POST` | `/api/projects/{id:guid}/audio-versions/{versionId:guid}/shares` | Member |
| `GET` | `/api/projects/{id:guid}/report-shares` | Viewer |
| `DELETE` | `/api/report-shares/{id:guid}` | Member |
| `GET` | `/api/report-sharing` | Viewer |
| `POST` | `/api/reports/{id:guid}/shares` | Member |

### Issues

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/issues/assignees` | Viewer |
| `POST` | `/api/issues/status` | Member |
| `GET` | `/api/issues/{issueId:long}` | Viewer |
| `PATCH` | `/api/issues/{issueId:long}` | Member |
| `GET` | `/api/issues/{issueId:long}/activity` | Viewer |
| `POST` | `/api/issues/{issueId:long}/comments` | Member |
| `DELETE` | `/api/issues/{issueId:long}/comments/{commentId:long}` | Member |
| `PATCH` | `/api/issues/{issueId:long}/comments/{commentId:long}` | Member |
| `POST` | `/api/issues/{issueId:long}/explanation` | Member |
| `POST` | `/api/issues/{issueId:long}/fix` | Member |
| `GET` | `/api/scans/{scanId:guid}/alt-text` | Viewer |
| `POST` | `/api/scans/{scanId:guid}/alt-text` | Member |
| `GET` | `/api/scans/{scanId:guid}/alt-text/export` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/documents` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/documents/export` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/links` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/links/export` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/media` | Viewer |
| `PUT` | `/api/alt-text/{id:guid}/review` | Member |
| `GET` | `/api/alt-text/{id:guid}/image` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/ai-review` | Viewer |
| `POST` | `/api/scans/{scanId:guid}/ai-review` | Member |
| `POST` | `/api/scans/{scanId:guid}/ai-review/plan` | Viewer |
| `PUT` | `/api/ai-review/findings/{findingId:long}/status` | Member |
| `POST` | `/api/ai-review/findings/{findingId:long}/issue` | Member |
| `GET` | `/api/ai-review/findings/{findingId:long}/image` | Viewer |
| `GET` | `/api/scans/{scanId:guid}/summary` | Viewer |
| `POST` | `/api/scans/{scanId:guid}/summary` | Member |
| `POST` | `/api/projects/{id:guid}/assistant/questions` | Viewer |
| `GET` | `/api/projects/{id:guid}/assistant/conversations` | Viewer |
| `DELETE` | `/api/projects/{id:guid}/assistant/conversations` | Viewer |
| `GET` | `/api/projects/{id:guid}/assistant/conversations/{conversationId:guid}` | Viewer |
| `DELETE` | `/api/projects/{id:guid}/assistant/conversations/{conversationId:guid}` | Viewer |
| `GET` | `/api/projects/{id:guid}/issues` | Viewer |
| `GET` | `/api/projects/{id:guid}/issues/export` | Viewer |
| `POST` | `/api/projects/{id:guid}/issues/status` | Member |
| `GET` | `/api/scans/{id:guid}/comparison` | Viewer |
| `GET` | `/api/scans/{id:guid}/issue-groups` | Viewer |
| `GET` | `/api/scans/{id:guid}/issue-groups/export` | Viewer |
| `POST` | `/api/scans/{id:guid}/issue-groups/status` | Member |
| `GET` | `/api/scans/{id:guid}/issues/{issueId:long}/screenshot` | Viewer |
| `GET` | `/api/scans/{id:guid}/issues/{issueId:long}/screenshot/before` | Viewer |

### Audits

| Method | Endpoint | Lowest role |
|---|---|---|
| `DELETE` | `/api/audit-reports/{reportId:guid}` | Member |
| `GET` | `/api/audit-reports/{reportId:guid}` | Viewer |
| `GET` | `/api/audit-templates` | Viewer |
| `POST` | `/api/audit-templates` | Member |
| `DELETE` | `/api/audit-templates/{templateId:guid}` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/assignments` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports/{reportId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports/{reportId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports/{reportId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports/{reportId:guid}/document` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/conformance-reports/{reportId:guid}/openacr` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/steps/{step}` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/findings` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/review` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/review` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/findings` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/findings/{findingId:long}` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/findings/{findingId:long}` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/findings/{findingId:long}/retest` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/retest` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/workspace` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/workspace/criteria/{criterion}` | Viewer |
| `GET` | `/api/audit-reports/{reportId:guid}/html` | Viewer |
| `GET` | `/api/audit-reports/{reportId:guid}/pdf` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}` | Admin |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/checklist` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/evidence` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/issues` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/result` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/evidence/{evidenceId:long}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/evidence/{evidenceId:long}/file` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/guided` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/guided/{test}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/guided/{test}/answers` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/guided/{test}/apply` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/lock` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/reports` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/reports` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/review` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/review/commission` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/review/questions/{number:int}` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/review/tests` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/review/tests/{testId:long}` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/review/tests/{testId:long}` | Member |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/sample` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/sample/freeze` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/sample/suggestion` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/statements` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/statements` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/statements/{statementId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/statements/{statementId:guid}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/statements/{statementId:guid}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/table` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/table/export` | Viewer |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}` | Viewer |
| `PUT` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}` | Member |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/files` | Member |
| `DELETE` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/files/{fileId:long}` | Member |
| `GET` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/files/{fileId:long}` | Viewer |
| `POST` | `/api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/issues` | Member |

### Alerts and webhooks

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/projects/{id:guid}/alerts` | Admin |
| `PUT` | `/api/projects/{id:guid}/alerts` | Admin |
| `GET` | `/api/projects/{id:guid}/webhooks` | Admin |
| `POST` | `/api/projects/{id:guid}/webhooks` | Admin |
| `DELETE` | `/api/projects/{id:guid}/webhooks/{webhookId:guid}` | Admin |
| `PUT` | `/api/projects/{id:guid}/webhooks/{webhookId:guid}` | Admin |
| `GET` | `/api/projects/{id:guid}/webhooks/{webhookId:guid}/deliveries` | Admin |
| `POST` | `/api/projects/{id:guid}/webhooks/{webhookId:guid}/test` | Admin |

### Issue trackers

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/projects/{id:guid}/issue-tracker` | Admin |
| `PUT` | `/api/projects/{id:guid}/issue-tracker` | Admin |
| `DELETE` | `/api/projects/{id:guid}/issue-tracker` | Admin |
| `GET` | `/api/projects/{id:guid}/issue-tracker/summary` | Viewer |
| `POST` | `/api/projects/{id:guid}/issue-tracker/test` | Admin |
| `POST` | `/api/projects/{id:guid}/issue-tracker/issues` | Member |
| `GET` | `/api/issues/{issueId:long}/tracker` | Viewer |
| `POST` | `/api/issues/{issueId:long}/tracker` | Member |
| `POST` | `/api/issues/{issueId:long}/tracker/refresh` | Member |
| `POST` | `/api/issues/{issueId:long}/tracker/retry` | Member |

### AI

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/ai` | Admin |
| `GET` | `/api/ai/assistant` | Admin |
| `PUT` | `/api/ai/assistant` | Admin |
| `GET` | `/api/ai/review` | Admin |
| `PUT` | `/api/ai/review` | Admin |
| `POST` | `/api/ai/providers` | Admin |
| `DELETE` | `/api/ai/providers/{id:guid}` | Admin |
| `PUT` | `/api/ai/providers/{id:guid}` | Admin |
| `POST` | `/api/ai/providers/{id:guid}/test` | Admin |
| `GET` | `/api/ai/status` | Viewer |
| `PUT` | `/api/ai/tasks` | Admin |
| `GET` | `/api/ai/usage` | Admin |

### Installation settings

| Method | Endpoint | Lowest role |
|---|---|---|
| `PUT` | `/api/appearance` | Admin |
| `GET` | `/api/report-branding` | Viewer |
| `PUT` | `/api/report-branding` | Admin |
| `DELETE` | `/api/report-branding/logo` | Admin |
| `PUT` | `/api/report-branding/logo` | Admin |
| `GET` | `/api/settings/digest` | Admin |
| `PUT` | `/api/settings/digest` | Admin |
| `DELETE` | `/api/settings/ldap` | Owner |
| `GET` | `/api/settings/ldap` | Owner |
| `PUT` | `/api/settings/ldap` | Owner |
| `POST` | `/api/settings/ldap/test` | Owner |
| `POST` | `/api/settings/ldap/test-user` | Owner |
| `DELETE` | `/api/settings/mail` | Admin |
| `GET` | `/api/settings/mail` | Admin |
| `PUT` | `/api/settings/mail` | Admin |
| `POST` | `/api/settings/mail/test` | Admin |
| `DELETE` | `/api/settings/saml` | Owner |
| `GET` | `/api/settings/saml` | Owner |
| `PUT` | `/api/settings/saml` | Owner |
| `POST` | `/api/settings/saml/refresh` | Owner |
| `DELETE` | `/api/settings/sso` | Owner |
| `GET` | `/api/settings/sso` | Owner |
| `PUT` | `/api/settings/sso` | Owner |
| `POST` | `/api/settings/sso/test` | Owner |
| `GET` | `/api/storage` | Admin |
| `POST` | `/api/storage/clean-up` | Admin |
| `PUT` | `/api/storage/retention` | Admin |

### Audit log

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/audit-log` | Admin |
| `GET` | `/api/audit-log/actors` | Admin |
| `GET` | `/api/audit-log/csv` | Admin |
| `GET` | `/api/audit-log/settings` | Admin |
| `PUT` | `/api/audit-log/settings` | Admin |

### Users

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/security-events` | Admin |
| `GET` | `/api/users` | Admin |
| `POST` | `/api/users` | Admin |
| `DELETE` | `/api/users/{id:guid}` | Owner |
| `POST` | `/api/users/{id:guid}/disable` | Owner |
| `POST` | `/api/users/{id:guid}/enable` | Owner |
| `POST` | `/api/users/{id:guid}/invitation` | Admin |
| `PUT` | `/api/users/{id:guid}/role` | Owner |

### Teams

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/teams` | Admin |
| `POST` | `/api/teams` | Admin |
| `GET` | `/api/teams/overview` | Admin |
| `DELETE` | `/api/teams/{teamId:guid}` | Admin |
| `PUT` | `/api/teams/{teamId:guid}` | Admin |
| `DELETE` | `/api/teams/{teamId:guid}/members/{userId:guid}` | Admin |
| `PUT` | `/api/teams/{teamId:guid}/members/{userId:guid}` | Admin |

### Own account and API tokens

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/account/notifications` | Viewer |
| `PUT` | `/api/account/notifications` | Viewer |
| `POST` | `/api/auth/logout` | Viewer |
| `POST` | `/api/auth/password` | Viewer |
| `GET` | `/api/tokens` | Viewer |
| `POST` | `/api/tokens` | Viewer |
| `DELETE` | `/api/tokens/{id:guid}` | Viewer |

### Rules and toolbar

| Method | Endpoint | Lowest role |
|---|---|---|
| `GET` | `/api/rules` | Viewer |
| `GET` | `/api/toolbar` | Viewer |
| `GET` | `/api/wcag/criteria` | Viewer |
