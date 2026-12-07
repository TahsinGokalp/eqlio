# Layout checks

The rule engine reads a page at the size it was loaded. Some barriers only show when someone zooms, narrows the window or widens the spacing of the text: content that has to be scrolled sideways, text cut off by a box that is too small, text that runs over other text. During a scan the worker changes each page in the real browser in these ways, at the scan's first screen size, compares what it sees with the page as it loaded, and measures the page's small controls. The findings are stored as issues of five rules of Eqlio's own, next to the rule engine's and the [keyboard checks](keyboard-checks.md), so they are listed, grouped, filtered, reported and counted in the [score](score.md) like any other issue.

The checks find what a browser can measure. They do not replace zooming and narrowing the page yourself, or trying it with a text spacing tool.

## What is checked

Every finding is either a **failure**, when the check shows the problem for certain, or a **result for review** ("needs review"), when it shows something a person has to judge. Only failures count as failures in the scan, the score and the alerts; a result for review becomes a failure only when someone reviews it as a problem.

| Rule | Criterion | How the page is changed | Failure | For review |
|---|---|---|---|---|
| `layout-reflow` | 1.4.10 Reflow (AA) | Viewport narrowed to 320 CSS pixels, its height kept | An element goes past the side of the screen; text newly cut off | An image or drawing wider than the screen; a part that scrolls sideways in a box of its own, or a box that cuts off content sideways (a carousel); text shortened with an ellipsis; text newly running over other text; the page scrolls sideways but no element can be named |
| `layout-text-spacing` | 1.4.12 Text Spacing (AA) | The criterion's spacing applied to every element: line height 1.5, letter spacing 0.12 em, word spacing 0.16 em, 2 em after paragraphs | Text newly cut off by a box | Text shortened with an ellipsis or a line clamp; text newly running over other text |
| `layout-resize-text` | 1.4.4 Resize Text (AA) | Laid out as at 200 % zoom: viewport half as wide and half as high in CSS pixels | Text newly cut off by a box | As for text spacing |
| `layout-target-size` | 2.5.8 Target Size (Minimum) (AA, WCAG 2.2 only) | Not changed | A clickable element with a role, a click handler or a tab index, smaller than 24 × 24 CSS pixels and without the space around it the criterion asks for | A form field drawn by the browser; a field with a label; an element known as clickable only by its pointer cursor |
| `layout-target-size-enhanced` | 2.5.5 Target Size (Enhanced) (AAA, WCAG 2.1 and 2.2; level AAA projects only) | Not changed | A clickable element, as for `layout-target-size`, smaller than 44 × 44 CSS pixels | As for `layout-target-size` |

How each check works, and what it cannot tell:

- **Before and after.** Before each change every piece of text on the page is measured: where its lines are and whether a box with hidden overflow (`overflow` other than `visible`) cuts any of them off. After the change it is measured again. Only what the change broke is reported: text that was cut off or overlapping already is not. A line counts as cut off when at least a quarter of its height, or 4 pixels, is outside the box. A box that shows none of its text at all is taken for a closed part of the page (a collapsed menu) and not reported. Two pieces of text overlap when their lines cover each other by at least a third of the smaller line. The box that cuts text off is reported; for an overlap, the element of the text that comes first.
- **Reflow and its exception.** At 320 pixels every element that reaches past the left or right edge is looked at, and only the outermost one is reported. Content that needs two dimensions to be used or understood may scroll sideways, as the criterion allows, and is never reported: data tables (a `table` with header cells, a caption or a header row, or the `table`, `grid` and `treegrid` roles; layout tables are not exempt), `pre`, `code`, `samp`, `kbd`, `canvas`, `video`, frames, `embed`, `object`, `math` and the `application` role, which covers most maps. An element made wide by such content inside it is not reported either. Content wider than the screen inside a box that fits it scrolls or is cut off in that box and is left for review. Elements entirely outside the screen (off-canvas menus) and elements of 1 pixel or less (visually hidden text) are not looked at. The check does not test content that needs vertical scrolling at a height of 256 pixels.
- **200 % zoom.** A browser zooming to 200 % lays the page out in a viewport half as wide in CSS pixels; that is what the check does. When the first screen size is narrower than 640 pixels, half of it would be narrower than the 320 pixels of the reflow check, and the zoom check does not run. Zooming only the text, which some browsers offer, is not checked.
- **Text spacing.** The spacing is applied with `!important` to every element, as the usual text spacing tools do; the page's own spacing is overridden even where it is wider.
- **Target size.** The rule engine's `target-size` rule already measures focusable controls. Every element it judged on the page, failed, passed or undecided, is left to it and only counted as a neighbour, so no control is counted twice. This check measures the other clickable elements: links, buttons, form fields and elements with a control role, a click handler or a tab index, and elements that set a pointer cursor their parent does not set. An element inside another clickable element is part of it. A link in a sentence, whose size the line of text sets, is not reported (the inline exception), nor is a small element with enough space around it: a circle of 24 pixels on its centre touches no other target and no other small target's circle (the spacing exception). The other exceptions, another control on the page that does the same and is large enough, and a size that is essential, are for a person to judge.
- **Target size (enhanced).** Level AAA asks for 44 × 44 CSS pixels and has no spacing exception. The rule engine has no rule for 2.5.5, so this check measures every clickable element in the same way, including those the engine's `target-size` rule judged; a small control can so have a finding of both rules, one for each criterion. The inline, browser-drawn and labelled-field cases are treated as above. Its findings do not count in the score, as for every rule that checks only level AAA criteria ([score.md](score.md)).

A rule reports at most 50 elements per page. The page is checked as it loads: menus, dialogs, tooltips and other states are not opened.

## Screenshots before and after

Each finding of the reflow, text spacing and zoom checks has two framed screenshots of its element: one of the page as it loaded and one taken while the change held, at 320 pixels, with the wider spacing or at 200 % zoom. Both are in CSS pixels, so the zoomed one shows the narrower layout at the same text size. The scan's results and the issue page show them side by side, labelled "Before" and with the change. Findings of the target size check have one screenshot, as the page is not changed. The screenshot limits of other findings apply (`ScreenshotsPerRule` and the others in [development.md](development.md)).

`GET /api/scans/{id}/issues/{issueId}/screenshot` returns the screenshot after the change and `…/screenshot/before` the one before; `hasBeforeScreenshot` on a finding says whether it has one. They are stored next to the other screenshots as `<n>-before.webp`.

## Settings and limits

Layout checks are on for new projects. They can be switched off on the project's form (**Layout**: "Check zoom, narrow screens, text spacing and target size") or with `settings.layoutChecks: false`. When they are off, or for the scan of a [user flow](user-flows.md), the layout rules do not run and do not mark earlier layout issues as fixed. A WCAG 2.1 project does not run the 2.5.8 target size check, a level A project runs none of them, as the first four criteria are level AA, and only a level AAA project runs the 2.5.5 check.

The checks run after the rule engine and the keyboard walk, at the scan's first screen size only, and undo each change before the next. At most 8,000 elements and 5,000 pieces of text are looked at per page.

## Time taken

After each change of the viewport the page gets 400 milliseconds, and two animation frames, to lay itself out again, as many sites resize with scripts. Measured on single small pages scanned alone at the desktop size (1280 × 720), with and without layout checks, three runs each (local run, one browser), the checks added about 1.9 seconds per page, most of it that waiting:

| Page | Scan without | Scan with |
|---|---|---|
| A page done well | 1.3 s | 3.1 s |
| A wide data table | 1.2 s | 3.0 s |
| Text cut off with wider spacing (one finding, two screenshots) | 1.1 s | 3.1 s |

Pages with many findings take longer for the screenshots. A site scanned often and known to have no layout problems can be scanned faster with the checks switched off.
