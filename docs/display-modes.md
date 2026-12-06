# Display modes

Many people do not see a site the way it looks by default. Some use a dark colour scheme, some ask their system for less motion, and some use a high contrast theme, which replaces the site's colours with a few of their own (forced colours). A site can look fine by default and still break in these modes: text that is easy to read in the light scheme can be dark grey on black in the dark one, an animation can keep running though less motion was asked for, and a button drawn only with its background colour can lose its edge when the colours are forced.

A project can have its pages checked in these modes too. They are off by default, as each one adds to the time a scan takes.

The checks find what a browser can measure. They do not replace looking at the site with a dark scheme, with reduced motion and with a high contrast theme yourself.

## The modes

| Mode | Media feature emulated | What is checked | Finding |
|---|---|---|---|
| Dark colour scheme (`dark`) | `prefers-color-scheme: dark` | The rule engine's contrast rules run again | As the rule engine decides: a failure or a result for review |
| Reduced motion (`reduced-motion`) | `prefers-reduced-motion: reduce` | Animations and content that keep moving (`reduced-motion`, 2.2.2 and 2.3.3) | Always for review |
| Forced colours (`forced-colors`) | `forced-colors: active` | Control edges and icons that disappear (`forced-colors-visibility`, 1.4.11); focus that can no longer be seen (`keyboard-focus-visible`, 2.4.7) | Always for review |

Each mode is checked after everything else on the page, at the scan's first screen size, on the page as it loaded: the browser switches the media feature on, the page gets two animation frames and 150 milliseconds for its scripts to follow, and the page is not loaded again. The mode is switched off before the next one.

### Dark colour scheme

Before and after the switch, the colours of every element (text, background, borders, outline, SVG fill and stroke, shadows, filters) and the image sources are summed up. If nothing changed, the page has no dark colour scheme: the mode is skipped on that page, and the scan's results say on how many pages it was skipped. This comparison takes a few milliseconds, so a site without a dark scheme is scanned in about the same time as without the mode.

Otherwise the rule engine's contrast rules run again (`color-contrast`, and `color-contrast-enhanced` in a project that checks it), and their findings are stored like any other, with a screenshot taken in the dark scheme.

### Reduced motion

With reduced motion asked for, two things are looked for:

- animations that are still running and will run forever, or for more than five more seconds (CSS animations and transitions, and animations started from scripts);
- elements that move within a parent that stays where it was, or fade, over a moment and a half: a ticker or a carousel moved by a script. Only the outermost moving element is named; when the height of the page changes meanwhile (content still loading), nothing is reported.

All of these are left for review. A pause or stop control meets 2.2.2 even if the preference is ignored, and 2.3.3 is a level AAA criterion; whether the motion is essential is for a person to judge as well.

### Forced colours

- **Control edges.** In the page's own colours, the controls with no border whose shape is drawn only by a background colour, a gradient or a shadow are noted. With forced colours, the browser takes these away; a control that still has no border or outline then has no visible edge.
- **Icons.** Small pictures without text (up to 96 pixels: SVG, an image set as a background, or a mask) in view are screenshotted before and after the switch. One that has detail before and is a single flat colour after has disappeared: typically an icon drawn with a mask and a background colour.
- **Focus.** With the keyboard checks on, each element reached with Tab (at most 40) is screenshotted with a margin of 8 pixels, without and with focus. If the two are the same, its focus cannot be seen with forced colours: often a focus style drawn only with a shadow.

All of these are left for review, each with a screenshot taken with forced colours.

## One finding, several modes

A finding of the same rule on the same element as one already found is not stored again: the mode is added to that finding's list of modes, as a finding seen at two screen sizes is one finding with both. Text that fails contrast in both schemes is one finding, found in the default mode and the dark colour scheme; text that fails only in the dark one is found in the dark colour scheme only.

Each finding of the scan's results and each element of an issue says which modes it was found in, when an extra mode is among them. The scan's results can be shown for one mode, as for one screen size, and the issue list of a project that checks extra modes has a mode filter. The API has the same filter, `mode`, on `GET /api/projects/{id}/issues`, `GET /api/scans/{id}/findings` and `GET /api/scans/{id}/rule-groups`, and gives `modes` with each finding, issue and element; findings stored before the modes existed are in the default mode.

An issue found only in a mode is marked fixed only by a scan that checks that mode again.

## Settings

The modes are chosen on the project's form (**Extra modes**) or with `settings.modes`, a list of `dark`, `reduced-motion` and `forced-colors`; empty by default. The scan of a [user flow](user-flows.md) and the [command-line tool](cli.md) do not check them. Without the reduced motion mode the `reduced-motion` rule does not run, and without the forced colours mode `forced-colors-visibility` does not; a level A project does not run the latter, as 1.4.11 is level AA.

## Limits

- The mode is switched on after the page loaded. Most sites follow at once, as their styles answer the media feature; a site whose script reads the preference only while the page loads is seen without its dark scheme (and skipped), or as ignoring reduced motion.
- Video is not part of the reduced motion check; [media](media.md) checks it.
- At most 50 findings of one rule per page and mode. The screenshot limits of other findings apply.
