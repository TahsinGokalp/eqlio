# Data retention

Scans take room: every page has its findings, screenshots and page contents, and reports add their files. A retention rule says how long the results of a project's scans are kept. Administrators and owners set it, and see how much room each project takes, under **Settings → Storage**.

## The rule

A rule has two limits, both optional:

| Limit | Meaning |
|---|---|
| Keep the latest scans | The results of this many latest finished scans of a project are kept (1 to 10,000) |
| Keep scans of the last days | The results of scans started within this many days are kept (1 to 36,500) |

A scan past either limit has its results removed. With neither set, results are kept for good, which is the default.

The installation has one rule, for every project without a rule of its own. A project can be given its own rule on the storage page (**Change rule**), including one with no limits, or set back to follow the installation's.

## What is removed and what is kept

When a scan's results are removed:

- **Removed:** its pages, findings (one per element and page), page contents read for the guided tests, keyboard walks, screenshots, reports and their files, and the screenshots of failed flow steps.
- **Kept:** the scan itself, with the counts and the score it had then, so the scan lists, the project score and the [trend charts](trends.md) do not change; what changed compared with the scan before it ([Scan comparison](scan-comparison.md)); every issue with its status history, review decision, assignee and comments.
- **Kept, without screenshots:** for each issue that no later scan found (most often a fixed issue), its findings in this scan and their pages, so the issue still has its rule, elements and pages and can be opened from the issue list.

The scan page says when a scan's results were removed. A scan whose results were removed is not compared with again; the next scan is compared with the latest scan whose results are kept.

These scans are never touched by a retention rule:

- scans still waiting or running;
- scans an audit's sample was drawn from, whatever state the audit is in: their results are evidence of the audit ([Audits](audits.md));
- the latest completed scan of each project, and of each of its journeys, which the next scan is compared with.

## The clean-up

The worker applies the rules every night at 03:30 UTC. `Retention__Schedule` changes the time with a cron expression (for example `0 2 * * 0` for Sundays at 02:00 UTC), set in a `compose.override.yml` for the worker ([install.md](install.md#settings)). **Apply the rules now** on the storage page runs the same clean-up at once.

Each clean-up records, for each project something was removed from, how many scans, pages, findings, reports and files went and how many bytes the files took. The storage page lists the latest 20 removals, and the worker's log says the same.

## Assistant conversations

Conversations with the [assistant](assistant.md) are kept for a period of their own, set under **Settings → AI assistance** (90 days without a new question by default). The same nightly clean-up removes those past it.

## Deleting scan data by hand

- **One scan:** the delete button on a scan's page deletes the scan with all its results and files. Its issues, their history and comments stay; issues the scan found last then point at the latest remaining scan that found them. The scan of a completed or locked audit's sample cannot be deleted (`409`).
- **All scan data of a project:** **Delete scan data** on the storage page, after a confirmation, deletes every finished scan of the project in the same way, so its trends start again. The project, its settings, issues, their history and comments stay. Scans of a completed or locked audit's sample and scans still waiting or running are kept.

Both are recorded with who did it, next to the clean-ups.

## Storage use

The storage page shows:

- the size of the whole database, as PostgreSQL reports it;
- the files in the storage directory: screenshots, report files and audit evidence;
- for each project, its scans (and of how many the results were removed), the size of its rows and the size of its files.

A project's database size is an estimate: the size of its rows in the scan, page, finding, report and issue tables, without indexes, and without the room a table has not given back yet (see below).

## Database size after removals

PostgreSQL does not shrink its files when rows are deleted: the room is reused for new rows, so after a clean-up the database stops growing rather than getting smaller. The autovacuum of the database container does this on its own. To give the room back to the disk after removing a lot of data, see [Database maintenance](install.md#database-maintenance).

## API

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/storage` | The installation's rule, the database and file sizes, each project's rule and use, and the latest 20 removals |
| `PUT` | `/api/storage/retention` | Set the installation's rule. Body: `{ "keepScans": 20, "keepDays": null }`; an empty limit means none |
| `POST` | `/api/storage/clean-up` | Apply the rules now; answers how much was removed |
| `PUT` | `/api/projects/{id}/retention` | Give a project its own rule: `{ "followInstallation": false, "keepScans": null, "keepDays": 90 }`, or `{ "followInstallation": true }` |
| `DELETE` | `/api/projects/{id}/scans` | Delete every finished scan of a project with its results; answers how much was removed |

All need the admin role. A scan's summary carries `prunedAt`, the time its results were removed, or `null`.
