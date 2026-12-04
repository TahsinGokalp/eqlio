# Scheduled scans

A project can be scanned on its own: every day, on chosen days of the week, or once a month, at a time of day in a time zone. A scheduled scan is a site scan from the project's home address with the project's settings at the moment it starts, the same as **Scan site** on the project page.

The schedule is set on the project page under **Scheduled scans**, or with `PUT /api/projects/{id}/schedule`:

```json
{
  "frequency": "weekly",
  "days": ["monday", "thursday"],
  "time": "09:30",
  "timeZone": "Europe/Berlin"
}
```

| Field | Rule | Default |
|---|---|---|
| `frequency` | `off`, `daily`, `weekly` or `monthly`; `off` removes the schedule | required |
| `days` | For `weekly`: at least one of `monday` … `sunday`; stored in week order | none |
| `dayOfMonth` | For `monthly`: 1 to 28, or 0 for the last day of the month. Days after the 28th are not offered, as a month without them would be left out | 1 |
| `time` | `HH:mm`, 00:00 to 23:59 | `03:00` |
| `timeZone` | An IANA time zone the server knows, such as `Europe/Istanbul` or `America/New_York` (Windows names are refused) | `UTC` |

Invalid values are refused with `400` and the errors per field. The answer, and `schedule` in `GET /api/projects/{id}`, holds the schedule (`null` when off), the next run (`nextRunAt`), and when the schedule last came due (`lastRunAt`) with what happened then (`lastOutcome`: `started` or `skipped`) and the scan concerned (`lastScanId`). The interface shows the next and last run in the schedule's time zone.

Each scan's `trigger` says whether someone started it (`manual`) or the schedule did (`scheduled`); the scan lists and the scan page show scheduled scans as such.

## How it runs

Each project with a schedule has one recurring background job (`scheduled-scan-<project id>`) with a cron expression and the time zone:

| Schedule | Cron |
|---|---|
| Daily at 03:00 | `0 3 * * *` |
| Weekly on Monday and Thursday at 09:30 | `30 9 * * 1,4` |
| Monthly on the 15th at 01:00 | `0 1 15 * *` |
| Monthly on the last day at 22:00 | `0 22 L * *` |

Saving the schedule creates or changes the job, and the next run is counted from then; turning it off or deleting the project removes the job. A job left behind by a project that no longer exists, or no longer has a schedule, removes itself when it comes due.

- **Summer time.** The time follows the zone's clock. A time the clocks skip when summer time starts (02:30 in Berlin on the last Sunday of March) runs when they have moved on (03:00); a time that happens twice when it ends runs the first time only.
- **One scan of a project at a time.** When a scan of the project is still waiting or running as the schedule comes due, no scan is started. The run is recorded as `skipped` with that scan and logged; the project page shows it with a link to the scan. The next run is not moved.
- **Missed runs.** While no worker runs, nothing is started. When a worker starts again, a run that came due meanwhile is made up once, however many were missed.
- **How many at once.** The jobs that start scheduled scans run on the worker's `schedules` queue, which has a worker of its own, so they do not wait behind scans. Scheduled scans run on the `scheduled` queue, whose workers (`Scanner:ScheduledConcurrency`, default 1) limit how many run at once; the others wait their turn. Scans started by someone run on the default queue (`Scanner:Concurrency`) and are not held back by scheduled ones. The limits are per worker process: with more than one worker container, each runs up to its own limit.

A scheduled scan that lost its worker resumes on the `scheduled` queue like any other scan ([Site scans](development.md#site-scans)).

## Tests

`tests/Eqlio.Tests/Scheduling` runs the job library's own recurring job scheduler against PostgreSQL with a clock the test moves: daily, weekly and monthly schedules (including the last day of February) in several time zones, both summer time changes in Berlin, a change of schedule, and a worker stopped for days making up one run. The same tests check that the next run the interface shows agrees with the scheduler. Other tests cover the start itself (a site scan with the project's settings on the `scheduled` queue, skipped while a scan waits or runs) and the API (validation, the stored job, removal with the project).
