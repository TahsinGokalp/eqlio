# Alerts by e-mail

A project can tell people by e-mail when a scan finds new critical issues, when a scan fails, or when the score falls. Alerts need a mail server, set once for the installation; until one is set, the interface hides the e-mail settings of projects and nothing is sent. For other systems, a project can also send its events to [webhooks](webhooks.md) and to [Slack, Microsoft Teams or Discord channels](chat-notifications.md). Each user can also get a [weekly digest](weekly-digest.md) of their projects.

## The mail server

Set under **Settings → E-mail**, or with `PUT /api/settings/mail`:

```json
{
  "host": "smtp.example.org",
  "port": 587,
  "security": "startTls",
  "userName": "eqlio@example.org",
  "password": "…",
  "fromAddress": "eqlio@example.org",
  "fromName": "Eqlio"
}
```

| Field | Rule | Default |
|---|---|---|
| `host` | Host name or address of the server | required |
| `port` | 1 to 65535 | 587 |
| `security` | `startTls` (the connection is upgraded and refused if the server does not offer it; usually port 587), `tls` (TLS from the start; usually port 465), or `none` (no encryption; only for a relay on a trusted network) | `startTls` |
| `userName` | The user to sign in as; empty when the server takes mail without signing in | none |
| `password` | Left out keeps the stored one, an empty string removes it | none |
| `fromAddress` | The sender's address | required |
| `fromName` | The sender's name | `Eqlio` |

The server's certificate is checked as usual. The password is stored encrypted with the installation's secrets key ring, like AI provider keys ([install.md](install.md#encrypting-the-key-rings)), and is never sent back by the API or written to the logs; the answer only says whether one is stored (`hasPassword`) and whether it can still be read (`passwordUnreadable`, after the key ring was lost). A stored password is only sent to the server and user it was entered for: changing either asks for it again.

**Send a test message** (`POST /api/settings/mail/test` with `{ "to": "me@example.org", "language": "en" }`) sends a short message right away and answers whether it was sent, or why not. `DELETE /api/settings/mail` removes the server; projects keep their recipients, and alerts start again when a server is set.

The mail server is not subject to the internal-network check of scanned sites and webhooks: it is set by whoever runs the installation, and is often on the internal network.

## A project's alerts

Set on the project page under **Alerts**, or with `PUT /api/projects/{id}/alerts`:

```json
{
  "recipients": ["web-team@example.org"],
  "newIssues": "critical",
  "scanFailed": true,
  "scoreDrop": 5
}
```

| Field | Rule | Default |
|---|---|---|
| `recipients` | Up to 20 addresses; repeats are dropped. Without any, no e-mail is sent | none |
| `newIssues` | `critical` (new critical issues), `serious` (new critical or serious issues), or `null` for none | `critical` |
| `scanFailed` | Whether a scan that failed or was interrupted sends an alert | `true` |
| `scoreDrop` | 1 to 100: an alert when the score falls by at least that many points against the scan it is compared with; `null` for never | `null` |

`GET /api/projects/{id}/alerts` answers these, whether they were ever saved (`saved`; until then the defaults are shown and nothing is sent), and whether a mail server is set (`mailConfigured`).

### When an alert is sent

Once, when a scan has finished:

- **New issues**: the scan completed and found issues of at least the chosen severity that the scan it is compared with did not find, or that are back after they were fixed. Which issues are new is decided by the [scan comparison](scan-comparison.md); the issues are those the [score](score.md) counts (failures of WCAG rules, not best practices), and an issue already ignored or marked a false positive is left out. The first scan of a project has nothing to compare with and sends no alert for new issues.
- **Failed scan**: no page could be checked, or the scan was interrupted because its worker stopped too often. A cancelled scan sends nothing.
- **Score drop**: the scan completed and its score is at least `scoreDrop` points lower than that of the scan it is compared with. Scores of different formula versions are not compared.

When more than one applies, one e-mail lists them all.

### The message

Each alert is one message to all of the project's recipients, in the project's language (English, Turkish, German, French or Spanish): a plain-text part and an HTML part with the same content. The HTML part sets its language, uses headings, a table with a caption and header cells for the issues, and links that say where they go; it has no images and does not rely on colour, so it reads the same in a screen reader or with styles turned off. It lists up to 20 new issues, most severe first, with the rule's name in the project's language, the severity and the number of pages, and counts the rest. A message about the score repeats that the score is not a statement of conformance.

With the installation's public address set (`EQLIO_PUBLIC_URL`, see [install.md](install.md#settings)), the message links to the scan; without it, it says to open the scan in Eqlio.

## How alerts are sent

When the worker finishes a scan (completed, failed or interrupted), it queues the scan's alerts on the `alerts` queue. The API runs a small background job server for that queue (`Alerts:Concurrency`, default 2), because the key ring that decrypts the mail password and webhook secrets is the API's; the worker never reads them. The job marks the scan as alerted first, so a scan reported twice sends its alerts once, then queues a delivery for each webhook event and sends the e-mail.

An e-mail that cannot be sent is tried three times, 20 seconds apart; then the reason is logged by the API (without the password) and the alert is dropped. Webhook deliveries have their own [retries and record](webhooks.md#retries-and-the-delivery-record).

Setting `Alerts:RunJobs` to `false` stops the API from running the job server. Alerts queued meanwhile wait in the database and are sent once a server runs again.
