# Accessibility score

Eqlio gives every scan, and every project, a score from 0 to 100. It summarises the automated checks of a scan in one number, so that scans of the same site can be compared over time.

> The score reflects only the automated checks. It is not a statement of conformance: automated checks cover only part of WCAG, and a person needs to check the rest. The interface says so wherever it shows a score.

## Formula, version 2

**What counts.** A scan's score is computed from its *counted issues*: the issues (see [Issue grouping](issue-grouping.md)) the scan found as failures (`violation`) of a rule that checks at least one WCAG success criterion, on pages the scan checked (`completed`). Left out are:

- results the engine could not decide on (`needsReview`), unless a person decided they are a `problem`, which makes them failures (see [Needs review](development.md#needs-review)); `notProblem` and `later` never count;
- best practices: rules that no success criterion requires;
- failures of rules that check only level AAA criteria, such as `color-contrast-enhanced` (1.4.6) or `layout-target-size-enhanced` (2.5.5), which run only in a level AAA project. They are counted apart, the same way, as `aaaIssues`, and shown next to the score. A rule that checks a level A or AA criterion as well, such as `reduced-motion` (2.2.2 and 2.3.3), counts as before. WCAG does not recommend AAA as a general policy for entire sites, and keeping these failures out keeps the scores of AA and AAA projects comparable;
- issues whose status is `ignored` or `falsePositive` (open and fixed issues count, so a past scan keeps counting what it found when the issue was fixed later);
- occurrences on pages that failed, were skipped or were not reached.

**Severity.** An issue's severity is the most severe impact of its occurrences in the scan. An unknown impact counts as minor.

| Severity | Weight *w* |
|---|---|
| critical | 10 |
| serious | 6 |
| moderate | 3 |
| minor | 1 |

**Share of pages.** For each counted issue, *p* is the number of checked pages it was found on and *n* the number of pages the scan checked. Findings stored before issues were grouped count as one issue each.

**Score.**

```
load  = Σ over counted issues of  w × p / n
score = floor(100 × K / (K + load)),  K = 6
```

- No counted issue: load 0, score 100. Any counted issue keeps the score at 99 or below.
- One critical issue on every page: 37. One serious issue: 50. One moderate: 66. One minor: 85.
- A critical issue on one page of ten weighs as much as a minor issue on every page (load 1, score 85).
- More issues, more severe issues and issues on more pages always lower the score, but it never reaches 0, so two poor scans can still be told apart.
- A scan that checked no page has no score (`null`).

The weights and *K* are in `src/Eqlio.Core/Scoring/AccessibilityScore.cs`; `AccessibilityScoreTests` checks the numbers on this page.

**Project score.** A project's score is the score of its latest finished scan (`completed`, `cancelled` or `interrupted`) that checked at least one page, whether it scanned the whole site or one page. The project page names that scan and links to it.

**Issue counts by severity.** Next to the score, the counted issues are given by severity (`critical`, `serious`, `moderate`, `minor`). They are the same issues the score counts, each once, however many pages it is on.

## Versions

The score is computed when it is asked for, from the scan's stored results and the current status and review decision of its issues. So it changes when a person ignores an issue, marks it a false positive or calls an undecided result a problem; it does not change on its own.

Every score carries the version of the formula it was computed with (`version`). Because scores are not stored, all scores shown at the same time use the same, current version. Any change to what counts, to the weights or to the formula raises the version and adds a section to this page. Scores of different versions are not comparable: a stored or exported score must be compared only with scores of the same version.

| Version | Changes |
|---|---|
| 1 | First formula |
| 2 | Failures of rules that check only level AAA criteria no longer count; they are given apart as `aaaIssues` |

## API

`score` is part of each scan summary (`GET /api/scans`, `GET /api/scans/{id}`, `GET /api/projects/{id}/scans` and each project's `lastScan` in `GET /api/projects`):

```json
"score": { "value": 37, "version": 2, "issues": { "critical": 1, "serious": 0, "moderate": 0, "minor": 0 }, "aaaIssues": 0 }
```

`GET /api/projects/{id}`, and each project in `GET /api/projects`, carries the project's score with the scan it comes from, or `null` while no scan has checked a page:

```json
"score": { "scanId": "…", "scannedAt": "2026-12-01T10:00:00+00:00", "value": 37, "version": 2, "issues": { … }, "aaaIssues": 0 }
```
