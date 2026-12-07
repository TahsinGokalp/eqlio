# Issue trackers

A project can be connected to GitHub, GitLab, Jira or Azure DevOps. Eqlio then opens its issues there, one issue in the tracker for one issue in Eqlio, and tells the tracker when the issue is fixed. The connection is set up on the project page under **Issue tracker**, by administrators and owners.

| Tracker | Versions | Issues are opened in |
|---|---|---|
| GitHub | github.com and GitHub Enterprise Server | one repository |
| GitLab | gitlab.com and self-managed GitLab | one project |
| Jira Cloud | Jira sites on `atlassian.net` (REST API 3) | one project |
| Jira Data Center or Server | self-hosted Jira (REST API 2) | one project |
| Azure DevOps | Azure DevOps Services and Azure DevOps Server | one project, as work items |

## Setting up

Choose **Connect an issue tracker**, then:

1. **Tracker**: one of the five above.
2. **Server address**: leave it empty for github.com, gitlab.com and dev.azure.com. For a self-hosted service, its address (`https://gitlab.example.org`); for Jira, the site (`https://example.atlassian.net`); for Azure DevOps Server, the server's path without the collection (`https://tfs.example.org/tfs`).
3. **Repository** or **Project**: `owner/repository` on GitHub; the project's path (`group/website`) or numeric id on GitLab; the project key (`WEB`) on Jira; `organization/project` on Azure DevOps (on a server, `collection/project`).
4. **Access token**: see [Tokens and permissions](#tokens-and-permissions). On Jira Cloud also the e-mail address of the account the token belongs to.
5. **Issue type** (Jira) or **Work item type** (Azure DevOps): `Bug` when left empty.
6. **Labels**: up to 10, added to every issue (tags on Azure DevOps; on Jira spaces become `-`). **Also add a label for the severity** adds `a11y:critical`, `a11y:serious`, `a11y:moderate` or `a11y:minor`.
7. **Assignees**: for each Eqlio user, the person in the tracker: a GitHub login, a GitLab user name or user id, a Jira Cloud account id, a Jira Data Center user name, or an Azure DevOps user's e-mail address. An issue assigned in Eqlio is assigned to that person when it is opened; without an entry it is opened unassigned.
8. **When an issue is fixed in Eqlio**: write a comment and close the issue (the default), only write a comment, or do nothing.
9. **Opening on its own**: open the new critical issues a scan finds (see [Opening issues](#opening-issues)).

**Test connection** reads the repository or project with the token, without changing anything, and shows its name or the tracker's reason for refusing. On Jira and Azure DevOps it also checks that the issue type exists. **Save connection** stores it.

## Tokens and permissions

Use a token made for Eqlio, with only the rights below. Create it under an account that may open issues in that one repository or project.

| Tracker | Token | Rights it needs |
|---|---|---|
| GitHub | A fine-grained personal access token (or a GitHub App's installation token) limited to the repository | **Issues: read and write** (Metadata: read is added on its own). A classic token needs `repo` for a private repository or `public_repo` for a public one. |
| GitLab | A project access token, group access token or personal access token | The `api` scope, and at least the Reporter role in the project (Planner on GitLab 17.7 and later is enough). |
| Jira Cloud | An API token of the account (Atlassian account → Security → API tokens), with the account's e-mail address | Project permissions **Browse projects**, **Create issues**, **Add comments**, **Create attachments**, **Transition issues**, and **Assign issues** if assignees are mapped. |
| Jira Data Center or Server | A personal access token (Profile → Personal access tokens), used as a bearer token | The same project permissions as Jira Cloud, for the token's user. |
| Azure DevOps | A personal access token of the organization (or collection) | The **Work Items (Read & write)** scope. |

The token is stored encrypted with the installation's secrets key ring ([install.md](install.md#encrypting-the-key-rings)), like webhook secrets. The API never sends it back, the interface shows the field empty, and neither the API's logs nor the audit log contain it: the audit log records the tracker, host and project only. Leaving the field empty when the connection is changed keeps the stored token, except when the tracker or its address changes: then the token must be entered again, so a stored token is never sent to another host. If the key ring is lost, the connection says so and every attempt fails until the token is entered again.

## Opening issues

On an issue's page, **Issue tracker → Open in …** opens it in the tracker. In an issue list of a project, tick issues and choose **Open … issues in …** (up to 100 at once). Members and above may open issues; everyone who can see the issue sees its link and state.

The issue in the tracker gets:

- a title with the rule's name, its id and the first page's path, for example `Images must have alternative text (image-alt) on /about`; a manual issue's title and criterion;
- a body with the rule and a link to its documentation, the rule's description, the severity, the WCAG success criteria, the affected pages (the first 10 and how many more), the element's selector and HTML, and a link to the issue in Eqlio (when the installation has a `PublicUrl`); in Markdown on GitHub and GitLab, in the Atlassian Document Format on Jira Cloud, in wiki markup on Jira Data Center and in HTML on Azure DevOps, with every value escaped. Texts are in English, like the rule engine's;
- the labels and the assignee above.

**The screenshot is not attached by default.** A screenshot can show a page behind a sign-in, and everyone who can see the tracker would see it. Tick **Attach the element's screenshot** to add it: it is uploaded to the GitLab project and shown in the issue, attached to the Jira issue, or attached to the Azure DevOps work item. GitHub's API takes no uploads, so on GitHub the issue is always opened without one. Issues opened on their own never get one.

**An issue is opened once.** Each Eqlio issue has at most one link to the tracker, kept by a unique index in the database: asking again, at the same time from two places, from a bulk action or from a scan, finds the link and opens nothing. Removing the connection keeps the links, so connecting again does not open the same issues a second time. When the tracker answers after a time-out with the issue already made, a retry can still make a second one; this is rare and shown nowhere in Eqlio.

**Opening on its own**: with **Open new critical issues found by a scan**, each completed scan opens its new critical failures, those the scan before did not find, at most 50 per scan. A project's first scan has nothing to compare with and opens none, so connecting a project does not flood the tracker with its backlog; open those by hand.

## When an issue is fixed

An issue is fixed when a scan no longer finds it where it was ([scan-comparison.md](scan-comparison.md)) or a person marks it fixed. Its issue in the tracker then gets, as set:

- **Write a comment and close the issue**: the comment says which scan no longer found it (or that a person marked it fixed) with a link to Eqlio, and the issue is closed: on GitHub as completed, on GitLab closed, on Jira moved through the first transition to a status in the Done category, on Azure DevOps set to the first state in the Completed category of its type;
- **Only write a comment**: the same comment, and people decide;
- **Do nothing**.

If a scan finds the issue again, it is open in Eqlio again and is told once more when it is fixed the next time. Eqlio does not reopen the issue in the tracker.

**The tracker does not change Eqlio.** When people close an issue in the tracker, its status in Eqlio stays as it is: only a scan or a person in Eqlio changes it. The issue's page shows the state in the tracker as it was last read (when the issue was opened or closed by Eqlio, or with **Check state**).

## Retries and rate limits

Opening an issue and telling the tracker it is fixed run in the background on the API's job server (the same queue as alerts), and each is tried up to six times: after 1 minute, 5 minutes, 30 minutes, 2 hours and 6 hours. When the tracker limits the rate (429, or GitHub's 403 with no requests left), the next attempt waits as long as the tracker asks (`Retry-After` or the reset time), up to 6 hours. A refused token (401), missing rights (403), an unknown project (404) or a refused address is not retried. The issue's page shows the attempts, the next one and the tracker's reason in English; **Try again** starts over after the last attempt failed.

## Addresses on the internal network

Every request to a tracker goes through the same internal-network check as [webhooks](webhooks.md#addresses-on-the-internal-network), when the connection is saved and at every request: a host that resolves to a private, loopback or link-local address is refused unless it is listed in `Scanner:AllowedPrivateTargets` (`EQLIO_ALLOWED_PRIVATE_TARGETS`; see [Settings](install.md#settings)). A self-hosted GitLab, Jira or Azure DevOps Server on the internal network must therefore be listed there. The connection is made to the address that was checked, redirects are not followed, so the token never goes to another host, and the organisation's proxy (`HTTPS_PROXY`) is used when set. The address must use `https`; plain `http` is accepted only for a host listed in `Scanner:AllowedPrivateTargets`.

## API

| Method and path | What it does | Role |
|---|---|---|
| `GET /api/projects/{id}/issue-tracker` | The connection, without the token; 204 when there is none | admin |
| `PUT /api/projects/{id}/issue-tracker` | Connect or change; `token` left out keeps the stored one | admin |
| `DELETE /api/projects/{id}/issue-tracker` | Remove the connection; links stay | admin |
| `POST /api/projects/{id}/issue-tracker/test` | Test the connection in the body (with the stored token when left out) | admin |
| `GET /api/projects/{id}/issue-tracker/summary` | Which tracker the project uses | viewer |
| `GET /api/issues/{issueId}/tracker` | The project's tracker and the issue's link | viewer |
| `POST /api/issues/{issueId}/tracker` | Open the issue; `{"includeScreenshot": true}` to attach the screenshot; 409 when already opened | member |
| `POST /api/projects/{id}/issue-tracker/issues` | Open up to 100 issues: `{"ids": [...]}`; answers how many are queued and skipped | member |
| `POST /api/issues/{issueId}/tracker/retry` | Try a failed step again | member |
| `POST /api/issues/{issueId}/tracker/refresh` | Read the issue's state in the tracker now | member |

Every endpoint, with its fields and answers, is described in the OpenAPI document at `/openapi/v1.json` ([development.md](development.md)).
