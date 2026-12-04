# Scan comparison

When a scan of a project completes, it is compared with the project's completed scan before it. Each issue that changed falls into one group:

| Group | Meaning |
|---|---|
| **New** | Found by this scan only, and never by an earlier scan of the project |
| **Back again** (`reopened`) | Found by this scan only, but an earlier scan before the one compared with had found it |
| **Fixed** | Found by the earlier scan only; this scan checked every page it was on, at every screen size it was found at there, and did not find it |
| **Still there** (`recurring`) | Found by both scans |

The result is stored with the scan (`ScanChanges`, and on the scan `ComparedScanId`, `ComparedPageCount` and `ComparedAt`). Scans that finished before comparisons were stored are compared when asked.

## What is compared

Only what both scans could see:

- **Pages both scans checked.** Pages are matched by address in the normalised form used for fixing issues ([Issue grouping](issue-grouping.md#when-a-scan-fixes-an-issue)), by the address a page was queued at and the one it ended on. A page that was not visited, was left out, or could not be loaded (an error, a timeout, a blocked address) is not checked, so an issue on it is in no group: **it is not counted as fixed**, and an issue found on a page the earlier scan did not check is not counted as new.
- **The same screen sizes.** An issue is fixed only when this scan checked its pages at every screen size it was found at; it is new or back again only when the earlier scan checked one of its pages at one of the sizes it is found at now.
- **The same rules.** An issue is fixed only when this scan ran its rule, and new or back again only when the earlier scan ran it. After the project's WCAG version or level changes, issues of the rules only one scan ran are in no group.

The groups cover failures and results the engine could not decide on alike; each issue in a list shows which it is. A person's status (ignored, false positive) does not change the group.

Comparing does not change an issue's status: that is done by the scan itself ([Issue status](development.md#issue-status)). The two follow the same rules, so an issue a scan counts as fixed is also marked as fixed, unless a person had ignored it.

## API

- `GET /api/scans/{id}` carries `comparison`: the scan compared with the completed scan before it, with the count of each group and up to ten of its issues, most severe first. It is `null` while the scan is not completed.
- `GET /api/scans/{id}/comparison` answers the same with up to `?limit=` issues per group (0 to 1,000, default 100). With `?with=<scan id>` it compares the scan with any other scan of the same project, earlier or later, computed on request (`stored: false`).
- The issue lists of a scan take `?change=new`, `reopened` or `recurring` (see [Issue lists](development.md#issue-lists)). A fixed issue is not among a scan's findings, so it is only in the comparison.

```json
{
  "scanId": "…", "earlierScanId": "…", "earlierCreatedAt": "2026-12-01T10:00:00Z",
  "laterScanId": "…", "laterCreatedAt": "2026-12-04T10:00:00Z",
  "commonPageCount": 12, "stored": true,
  "new": { "count": 1, "items": [ { "id": 42, "ruleId": "link-name", "impact": "serious", "…": "…" } ] },
  "reopened": { "count": 0, "items": [] },
  "fixed": { "count": 1, "items": [ { "id": 7, "scanId": "<earlier scan>", "…": "…" } ] },
  "recurring": { "count": 30, "items": [] }
}
```

Items have the shape of the issue lists; a fixed issue is shown as the earlier scan found it. `earlierScanId` is `null` when there was nothing to compare with, and also when the earlier scan was deleted since (then `laterScanId` is still set and the counts are kept).

## Interface and reports

- The scan page has a **What changed in this scan** section with the four counts, the new, back again and fixed issues, and a link to the scan's issue list filtered to the new or back again ones.
- A scan's issue list has an **In this scan** filter: new, back again, still there.
- HTML and PDF reports have a short summary of the changes, with the counts, in the summary section.

The code is `src/Eqlio.Core/Scans/ScanComparison.cs` and `src/Eqlio.Api/IssueEndpoints.Comparison.cs`; the tests are `tests/Eqlio.Tests/Crawling/ScanComparisonScanTests.cs` (real scans of a test site that changes between them) and `tests/Eqlio.Tests/Issues/ScanComparisonApiTests.cs`.
