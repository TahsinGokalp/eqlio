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

## Fingerprint

The fingerprint is the SHA-256 of four lines:

1. the kind: `Violation` or `NeedsReview` (an element the engine could not decide on is tracked apart from one that failed)
2. the rule id
3. the element's normalised path
4. the element's normalised markup (the HTML skeleton)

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
