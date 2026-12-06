# Issue priority

Eqlio gives every issue a priority: a number that answers "what should I fix first?". Issue lists are sorted by it unless another order is chosen, the project page shows the five open issues with the highest priority, and each issue's page says why it has its priority.

> The priority is computed from the automated findings with a fixed formula. It uses no AI and no visitor data (Eqlio does not track visitors), so the same findings always give the same priority and the same order. It suggests an order for fixing; it is not a statement of conformance.

## Formula, version 1

For each issue:

```
priority = severity × reach × level × groups × important
```

**Severity.** The most severe impact of the issue's occurrences in the list, with the weights of the [accessibility score](score.md). An unknown impact counts as minor.

| Severity | Weight |
|---|---|
| critical | 10 |
| serious | 6 |
| moderate | 3 |
| minor | 1 |

**Reach.** With *p* the pages the issue is on and *n* the pages its scan checked:

```
reach = 1 + 4 × p / n + (2 if p ≥ 2)
```

An issue found on two or more pages is the same element on each of them, such as a shared header, footer or component (see [Issue grouping](issue-grouping.md)), so one fix covers all of them; it gets 2 on top. An issue on every checked page of a one-page scan has a reach of 5; a shared issue on every page has 7. An issue recorded from an audit has no scan: its share of pages is not counted (reach 1).

**Level.** The lowest WCAG level among the success criteria the issue's rule checks, so level A comes before level AA:

| Level | Factor |
|---|---|
| A | 1.3 |
| AA | 1.0 |
| AAA | 0.7 |
| none (a best practice) | 0.5 |

**Groups.** `1 + 0.1 × g`, where *g* is the number of user groups the issue's success criteria mostly affect (see below). A best practice affects none in this table (factor 1).

**Important.** 1.5 when the issue is on at least one page that matches one of the project's important page patterns, otherwise 1.

The priority is shown rounded to a whole number. Lists sort by the exact value, highest first, then by severity, pages, rule and issue, so the order is always the same. Pages and their share are counted in the list as filtered: a list narrowed to some pages counts only the occurrences on them, as its page counts do.

Examples, for a critical issue of a rule that checks 1.1.1 (level A, three groups: factor 1.3 × 1.3):

| Issue | Reach | Priority |
|---|---|---|
| In the shared header, on all 10 checked pages | 1 + 4 + 2 = 7 | 118 |
| On 1 of 10 checked pages | 1 + 0.4 = 1.4 | 24 |
| On 1 of 10 checked pages, which is important | 1.4 | 35 |

The weights are in `src/Eqlio.Core/Issues/IssuePriority.cs`; `IssuePriorityTests` checks the numbers on this page, and `IssuePriorityApiTests` checks that a critical issue in a shared header is listed before the same issue on one page.

## User groups

Which groups a failure mostly affects is Eqlio's own estimate, drawn from the WCAG "Understanding" documents; WCAG does not assign criteria to groups. The groups are `blind` (blind and screen reader users), `lowVision`, `colour` (colour vision deficiency), `deaf` (deaf and hard of hearing), `motor` (limited movement: keyboard, switch and voice users), `cognitive` (cognitive and learning disabilities) and `seizures`. Every success criterion in the catalogue has at least one group; the table is `UserGroups.ByCriterion` in the same file, and a test checks that no criterion is missing.

## Important pages

A project can name its most important pages (`settings.importantPatterns`; **Important pages** in the project's settings): paths that start with `/`, with `*` for any characters, matched against the whole path and query string as the include and exclude patterns are. A page matches by the address it was queued at or the one it ended on after redirects. Up to 50 patterns. Scans do not use them; they only raise the priority of issues found on those pages.

## Versions

The priority is computed when it is asked for, from the stored findings and the project's current important pages; it is not stored. Each priority carries the version of the formula (`version`). Any change to the weights, the formula or the user group table raises the version and adds a row here.

| Version | Changes |
|---|---|
| 1 | First formula |

## API

Each item of the issue lists (`GET /api/scans/{id}/issue-groups`, `GET /api/projects/{id}/issues`) and the issue's detail (`GET /api/issues/{id}`) carry `priority`:

```json
"priority": {
  "value": 118, "version": 1, "impact": "critical", "pages": 10, "checkedPages": 10,
  "shared": true, "level": "A", "groups": ["blind", "deaf", "cognitive"], "important": false
}
```

`sort=priority` is the lists' default order (`dir=desc`); the CSV and JSON exports follow the same order. `checkedPages` is 0 for an issue recorded from an audit.
