# Keyboard checks

The rule engine reads a page as it is; it does not press keys. Some keyboard barriers only show when someone moves through the page with the Tab key. During a scan the worker does that in the real browser: on every page, at the scan's first screen size, it presses Tab from the top of the page, records each element the focus reaches, and checks what it sees at each one. The findings are stored as issues of six rules of Eqlio's own, next to the rule engine's, so they are listed, grouped, filtered, reported and counted in the [score](score.md) like any other issue.

The checks find what a browser pressing Tab and Escape can see. They do not replace trying the page with a keyboard, which the [guided keyboard test](guided-tests.md) walks a person through.

## What is checked

Every finding is either a **failure**, when the walk shows the barrier for certain, or a **result for review** ("needs review"), when it shows something a person has to judge. Only failures count as failures in the scan, the score and the alerts; a result for review becomes a failure only when someone reviews it as a problem.

| Rule | Criterion | Failure | For review |
|---|---|---|---|
| `keyboard-focus-visible` | 2.4.7 Focus Visible (AA) | Nothing on screen changes when the element gets focus | Fewer than 10 pixels change; or focus lands on an element that is outside the screen or smaller than 2 × 2 pixels |
| `keyboard-focus-obscured` | 2.4.11 Focus Not Obscured (Minimum) (AA, WCAG 2.2 only) | Fixed or sticky content with a background of its own covers the focused element entirely | The covering content has no background of its own |
| `keyboard-trap` | 2.1.2 No Keyboard Trap (A) | Tab keeps the focus on one element, or circles in a part of the page without a button or a link, and Escape does not release it | Focus circles in a part of the page that has a button or a link, and Escape does not release it |
| `keyboard-skip-link` | 2.4.1 Bypass Blocks (A) | One of the first three stops links to an anchor on the same page whose target does not exist, or following it does not move the focus to the target | No such link among the first three stops, while at least 5 stops come before the main landmark (or 10 stops on a page without one) |
| `keyboard-focus-order` | 2.4.3 Focus Order (A) | — | Focus jumps back up the page by more than half the screen height (at least 200 pixels), or an element has a positive `tabindex` |
| `keyboard-unreachable` | 2.1.1 Keyboard (A) | — | An element looks clickable (a pointer cursor set on it, or an `onclick` attribute) but cannot get focus and holds nothing that can |

How each check works, and what it cannot tell:

- **Visible focus.** At each stop the element's look is compared with focus and without it: the outline, borders, shadow, background, colour, underline, opacity, transform and filter of the element, its `::before` and `::after`, and its parent. A change in any of these that draws something (an outline without width or style does not) is taken as a visible indicator. When nothing changed, the screen around the element (8 pixels on every side) is captured with and without focus and compared pixel by pixel, with transitions finished. So an indicator drawn by a script, or on an element further away, can be missed and reported as a failure; and a change is taken as visible however faint its contrast, which 2.4.7 does not measure. Elements covered by fixed content, and frames, are not compared.
- **Focus under fixed content.** Five points of the focused element (its centre and corners) are checked for fixed or sticky content above it after the browser has scrolled the element into view. Covered at all five points counts as entirely covered. Partly covered elements are shown in the tab order but not reported: 2.4.11 allows them. Content that does not take pointer events is not seen.
- **Keyboard traps.** A trap is found when Tab reaches an element already reached without the focus having left the page in between, or does not move for two more presses in a row. The scanner then presses Escape and Tab again; focus that reaches anything else got out, and the walk goes on. The check uses only Tab and Escape: a widget left by another key that the page explains, or a dialog closed with one of its buttons, is for a person to judge. After a trap, the rest of the page is not walked.
- **Skip links.** A link among the first three stops whose address is an anchor on the same page counts as a skip link. The scanner focuses it, presses Enter and then Tab, and checks that focus is at the target or after it. A page can bypass its blocks with landmarks and headings too, which is why a missing skip link is only for review; a page with no landmark, heading or skip link at all is found by the rule engine's own `bypass` rule.
- **Tab order.** Positions on the page are compared from one stop to the next. Stops in fixed or sticky content, in frames, or without a size are left out, since their place on the page says nothing about order. Layouts that read in columns can jump back up on purpose; a person decides.
- **Clickable elements out of reach.** Only the element that sets the pointer cursor is reported, not its children; labels, elements inside a focusable element or a label, hidden elements and elements smaller than 8 × 8 pixels are left out. At most 20 per page.

A rule reports at most 50 elements per page.

## The tab order in the interface

The scan page links each walked page to its **Tab order**: a summary (how many stops, why the walk ended, the skip link, the screen size and the time taken), the page's screenshot with each stop framed and numbered in order (stops that need attention have a dashed red frame and a square number), and the same stops as an ordered list with each element's name, role, selector and what the walk saw. The list is the text alternative of the picture. The screenshot is taken before the walk, at most 8,000 pixels high (`FullPageMaxHeight`); stops in fixed content are drawn where they sit at the top of the page.

`GET /api/scans/{id}/pages/{pageId}/keyboard` returns the walk, `GET …/keyboard/screenshot` the screenshot; `hasKeyboard` on a page of `GET /api/scans/{id}/pages` says whether it has one.

## Settings and limits

Keyboard checks are on for new projects. They can be switched off on the project's form (**Keyboard**: "Press Tab through every page") or with `settings.keyboardChecks: false`. When they are off, or for the scan of a [user flow](user-flows.md), the keyboard rules do not run and do not mark earlier keyboard issues as fixed. The skip link check only follows links to an anchor on the same page; Tab, Escape and that Enter are the only keys pressed.

The walk is made at the scan's first screen size only. Its limits are set in the worker's `Scanner` configuration section:

| Setting | Default | Meaning |
|---|---|---|
| `KeyboardMaxStops` | 100 | Most stops recorded per page; the rest of the page is not walked |
| `KeyboardSeconds` | 20 | Longest a page's walk may take; the stops reached by then are kept |

A frame counts as one stop: the stops inside it are not checked, and Tab is pressed at most 50 times inside one frame before the walk ends. Elements inside shadow roots are reached and checked, but their screenshot shows the shadow host.

## Time taken

Most stops cost a few milliseconds: the style comparison settles them. The pixel comparison takes two small screenshots and is what makes a page slow, so a site whose focus indicator was removed everywhere is the slowest case. Measured on one page scanned alone at the desktop size (1280 × 720), with and without keyboard checks, three runs each (local run, one browser):

| Page | Stops | Scan without | Scan with | Of which the walk |
|---|---|---|---|---|
| A short page | 7 | 1.2 s | 1.4 s | 0.2–0.3 s |
| A page done well (skip link, form, footer) | 11 | 1.2 s | 1.4 s | 0.25 s |
| 100 links, the browser's own focus indicator | 100 (limit) | 1.6 s | 2.8 s | 1.2 s |
| 100 links, focus indicator removed (`outline: none`) | 100 (limit) | 1.6 s | 10.1 s | 8.4 s |

The walk also stores one more screenshot of the page. A site with many long pages without a focus indicator can be scanned faster with a lower `KeyboardMaxStops`.
