# Audit log

The audit log records who did what and when: sign-ins, and changes to users, API tokens, projects, stored secrets, audits and data. Administrators and owners read it under **Audit log** in the side menu and at `GET /api/audit-log`; members and viewers cannot see it.

## What is recorded

| Area | Events |
|---|---|
| Sign-in | Signing in (password, single sign-on, first-run setup) and failed sign-ins (wrong password, unknown account, disabled account, invitation not accepted, account locked, too many attempts, refused by single sign-on), changing one's own password |
| Users and roles | Invitations, renewed and accepted invitations, role changes, disabling, enabling and deleting users, accounts created, linked or given a role by single sign-on, the emergency commands run on the server |
| API tokens | A token created (its name, scope and expiry) and revoked |
| Projects | A project created, its settings, toolbar, schedule or retention rule changed, and the project deleted; user flows created, changed and deleted |
| Secrets | AI providers, the mail server, single sign-on, a project's sign-in details, the secrets of user flows and webhooks. The entry says that a secret changed, never what it is |
| Audits | An audit locked (completed) and an audit deleted |
| Data | A scan, a report, all scans of a project or a project deleted, the installation's retention rule changed and the clean-up started by hand |
| Sharing | A report link created and revoked |
| The log itself | Its retention period or address setting changed |

Each entry has:

- when it happened (UTC on the server; the interface shows local time);
- who: the user, and the API token's name when the change came through a token. A failed sign-in has no user; it keeps the address that was typed, but only when it is an e-mail address, so a password typed into the wrong field is never kept;
- what: the kind of event and a short description in English;
- which record: its kind (project, scan, audit, report, flow, API token, user, settings) and id, and the project;
- before and after: the changed fields as they were and as they are, as JSON objects. Fields whose names suggest a secret (password, secret, token, key, cookie, credential) show only `***`; a summary longer than 2,000 characters keeps only the names of the changed fields;
- the client's IP address, unless turned off (see below). Behind a reverse proxy, the address comes from `X-Forwarded-For` only when the proxy is trusted ([install.md](install.md)).

Passwords, tokens, API keys and other secrets are never written to the log; a test checks every entry, the database rows and the CSV download for them.

## Reading the log

The page lists entries newest first, 50 at a time, and filters by who, event kind and a date range (in the browser's time zone). **Download CSV** downloads the filtered entries (up to 100,000) as UTF-8 CSV with the columns `id`, `at_utc`, `kind`, `actor`, `token`, `ip_address`, `target_user`, `project_id`, `project`, `record_type`, `record_id`, `detail`, `before` and `after`. Texts that a spreadsheet would read as a formula start with an apostrophe.

The API takes the same filters: `actor` (an e-mail address), `kind` (event kinds separated by commas, for example `signInFailed,roleChanged`), `from` and `to` (ISO 8601), `page` and `pageSize` (up to 200); `GET /api/audit-log/csv` takes them too, with `delimiter=semicolon` for spreadsheets that expect it. The users page keeps showing the latest entries (`GET /api/security-events`).

## Entries cannot be changed

Entries are only added. Neither the interface nor the API has a way to change or delete one: the only route of the log that is not a read is its settings. Entries go only when they are older than the retention period, removed by the worker's nightly clean-up (the same job as data retention, [retention.md](retention.md)). When a user is deleted, their entries stay with their e-mail address.

## Retention and IP addresses

Under **Audit log → Settings** an administrator sets:

- **Keep entries for** 30 to 3,650 days; 365 by default.
- **Keep IP addresses**: on by default. An IP address is personal data. With the setting off, new entries keep no address, including the entry that records turning it off; entries made before keep theirs until they reach the end of the retention period. Turn it off when your organisation has no reason to keep addresses, or shorten the retention period to what your privacy policy says.

Both changes are recorded in the log. The settings are at `GET` and `PUT /api/audit-log/settings`.
