# Issue grouping

A rule that fails on an element in a shared header, footer or component is found on every page that has it. Eqlio stores it as **one issue** with **an occurrence on each page**, so it is counted once and fixed once.

## Data

| Table | What a row is |
|---|---|
| `Issues` | One issue of a project: one rule failing on one element, identified by its fingerprint. Unique per project and fingerprint. Keeps when a scan first and last found it, and the last scan that found it. |
| `ScanIssues` | One occurrence: the element in one scan, on one page, with the screen sizes (`desktop`, `mobile`) it failed in. `IssueId` links it to its issue. |

A later scan of the same project links its findings to the issues that already exist, so the number of issues does not grow when nothing changed. Findings stored before issues were grouped have no `IssueId`.

Each issue also has a status and a note, with a history of their changes in `IssueStatusChanges`; how scans change the status is described in [Issue status](development.md#issue-status).

When a scan is deleted, the issues it was the last to find point at the latest remaining scan that found them. Issues are deleted with their project.

## When a scan fixes an issue

A completed scan marks an open issue as fixed only when it could have found it and did not:

- **The rule ran.** The scan ran the issue's rule. The rules a scan runs follow the project's WCAG version and level (see [Rules and success criteria](development.md#rules-and-success-criteria)); when they change, issues of rules the scan no longer runs stay open, and the next scan that runs their rule decides.
- **The pages were checked.** Every page the issue was last found on was checked, at every screen size it was found at there.
- **Nothing newer found it.** No other scan found the issue after this one started.

Pages are matched across scans by address, in a normalised form, so a change of form alone does not keep an issue open:

- the scheme (`http`, `https`), the letter case of the host, a final dot after it, the default port, the fragment and a trailing slash on the path are left out;
- query parameters are sorted, and tracking parameters (`utm_*`, `gclid`, `fbclid` and the like) are left out.

The path, its letter case, the other query values, a non-default port and the host itself (`www.` too) still tell pages apart. Each page has two addresses: the one it was queued at and, after redirects, the one it ended on. Two pages match when any of their addresses match, so an issue found on `/old` is fixed by a scan of `/new` when `/old` now redirects there, and an issue found where `/start` redirected to `/home` is fixed by a scan that checks `/home` directly.

The code is `FixMissingAsync` in `src/Eqlio.Core/Issues/IssueStatusRules.cs` and `src/Eqlio.Core/Scans/PageAddress.cs`; the tests are `tests/Eqlio.Tests/Issues/IssueStatusRulesTests.cs` and `tests/Eqlio.Tests/Scanning/PageAddressTests.cs`.

## Fingerprint

The fingerprint is the SHA-256 of three lines:

1. the rule id
2. the element's normalised path
3. the element's normalised markup (the HTML skeleton)

**Finding type.** The type (a failure, or a result the engine could not decide on) is not part of the fingerprint. When the engine could not decide on an element and a later scan finds it failing, or the other way round, the finding is linked to the same issue, which takes the type found last; its status, note and history stay. Within one scan a failure wins: if the element fails on one page and is undecided on another, the issue is a failure. Each occurrence keeps the type it was found with, so the issue list (failures) and the review list (undecided results) each count the occurrences of their type. The migration `IssueFingerprintWithoutKind` computed the stored fingerprints again without the type and merged an element stored as two issues, one per type, into the one found last.

**Path.** The rule engine reports each element's full path from the document root (its ancestry selector, for example `html > body > header:nth-child(1) > a:nth-child(2) > img`). The full path is used rather than the shortest unique selector, because the shortest selector of the same element differs from page to page. To normalise it:

- position numbers are removed: `:nth-child()`, `:nth-of-type()`, `:nth-last-child()`, `:nth-last-of-type()`, `:first-child`, `:last-child`, `:only-child` and their `-of-type` forms, so an element moved by a banner or a new menu item keeps its fingerprint
- in ids, classes and attribute values, every part (split at `-`, `_`, `:` and `.`) that contains a digit becomes `*` (`#menu-item-123` → `#menu-item-*`, `#ember482` → `#*`); a name with a CSS escape (`#\:r1\:`) becomes `*`
- an element inside frames or shadow roots keeps each part of its path, joined with ` | `

**HTML skeleton.** From the element's markup (cut at 2,000 characters, as stored):

- only opening tags remain; text, comments and closing tags are removed
- of the attributes only those that identify the element are kept: `role`, `type`, `name`, `for`, `href`, `src`, `action`, `method`, `rel`, sorted by name
- `id`, `class`, `style`, `aria-*`, `data-*` and attributes that hold text (`alt`, `title`, `aria-label`, `value`, `placeholder`) are removed: they carry generated values, state such as the current page, or text that changes
- addresses lose their query and fragment; path segments that look generated (UUIDs, long letter-and-digit hashes, hexadecimal build hashes such as `logo.3f2a1b9c.png`) become `*`. Plain numbers stay, so `/item/1` and `/item/2` are different links

The code is `src/Eqlio.Core/Issues/IssueFingerprint.cs`; its tests are in `tests/Eqlio.Tests/Issues`.

## Limits

- Elements with the same path and skeleton that differ only in text are one issue (for example two buttons without a name next to each other in the same container). On one page they are two occurrences.
- A shared element placed at a different depth in another page template (an extra wrapper) gets a different fingerprint.
- Classes are not part of the skeleton, and the path from the engine has none, so a change of class alone does not separate two elements.
