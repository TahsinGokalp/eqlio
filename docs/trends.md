# Trends

The project page has a **Trends** section with three charts of the project's scans over time:

| Chart | What it shows |
|---|---|
| **Score over time** | The [accessibility score](score.md) of each scan |
| **Counted issues by severity** | The issues each scan counts in its score, by their most severe impact (critical, serious, moderate, minor) |
| **New and fixed issues per scan** | For each completed scan, the issues that are new, back again and fixed since the completed scan before it ([Scan comparison](scan-comparison.md)) |

A period can be chosen above the charts: the last 30 days, 90 days, 12 months, or all scans (the default).

## Which scans

The charts show the project's finished scans (`completed`, `cancelled` or `interrupted`) that checked at least one page, oldest first: the scans a project score can come from. Scans of the whole site and of one page are both shown, so a one-page scan between site scans can move the score; each scan's row in the data table says which it was, how many pages it checked, whether it was stopped and whether the schedule started it.

- A scan that failed, or checked no page, has no score and is left out.
- The changes chart has a value only for completed scans that had a completed scan before them; the others are marked "not compared" in its table and have no bar.
- Points are spaced evenly, one per scan, not by the time between scans; the axis gives the date of each.
- At most 500 scans are shown, the latest; with more in the period, the section says so.

Two scans are needed for a trend. With none or one in the period, the section says why there are no charts yet.

## Score versions

Scores are computed when they are asked for ([Versions](score.md#versions)), so all scores in a chart normally use the same, current formula version. Each scan in the data table shows its version. If the versions in a chart differ, a dashed line marks where the version changes and a note under the chart says that scores of different versions do not compare.

## Accessibility of the charts

- Each chart has a **Show the data as a table** control under it that opens a table with the same values, with a caption, column headers and the date of each scan as the row header.
- Series are told apart not only by colour: the severity lines each have their own marker shape (diamond, triangle, square, circle) and line style, and the change bars each have their own fill (solid, hatched, dotted). A legend names every series with its marker or fill.
- The scans of a chart are one Tab stop. The arrow keys, Home, End, Page Up and Page Down move between them; each is read out with its date and all of its values, and the same text is shown under the chart, also when pointing at a scan with the mouse.
- Severity colours and change colours are fixed (`--severity-*`, `--change-*` in `web/src/style.css`) and do not follow the theme colour; the score line uses the theme colour. Every chart colour reaches 3:1 against the page and card backgrounds in the light and dark theme (`src/styles/theme.test.ts`).
- The charts have no animation, so nothing moves whether or not reduced motion is asked for.

The charts are drawn as SVG by `web/src/components/trends/TrendChart.vue`, without a chart library.

## API

`GET /api/projects/{id}/trend` answers the project's scans as above, oldest first. `?from=` and `?to=` (ISO 8601 times, both included) limit them to scans started in that range; `from` after `to` is refused (`400`).

```json
{
  "projectId": "…", "from": "2026-11-04T00:00:00Z", "to": null,
  "scoreVersion": 1, "total": 2,
  "points": [
    {
      "scanId": "…", "createdAt": "2026-11-10T10:00:00Z", "status": "completed", "mode": "site", "trigger": "manual",
      "checkedPages": 12,
      "score": { "value": 42, "version": 1, "issues": { "critical": 1, "serious": 2, "moderate": 0, "minor": 1 } },
      "changes": null
    },
    {
      "scanId": "…", "createdAt": "2026-11-17T10:00:00Z", "status": "completed", "mode": "site", "trigger": "scheduled",
      "checkedPages": 12,
      "score": { "value": 60, "version": 1, "issues": { "critical": 0, "serious": 2, "moderate": 0, "minor": 1 } },
      "changes": { "comparedScanId": "…", "new": 0, "reopened": 0, "fixed": 1 }
    }
  ]
}
```

`score` has the shape of a scan's score ([API](score.md#api)). `changes` uses the comparison stored with the scan; a completed scan that finished before comparisons were stored is compared when asked. `total` is the number of scans in the range, which is more than the points listed when there are over 500.

The code is `src/Eqlio.Api/Projects/ProjectTrend.cs`; the tests are `tests/Eqlio.Tests/Projects/ProjectTrendApiTests.cs` and `web/src/pages/trends.test.ts`.
