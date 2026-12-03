# Visitor toolbar

The visitor toolbar lets a visitor change how a site is shown to them: text size, spacing, a readable font, colour modes, link highlighting, stopping animations, a reading guide and reading aloud. It is a comfort feature. It does not fix a site's accessibility issues and does not make a site conformant; it changes only the look, for the visitor who asked for it ([decision 8](decisions.md)).

It is one script without dependencies, in `toolbar/`, apart from the rest of Eqlio.

## Adding it to a site

Load it from an Eqlio installation:

```html
<script src="https://eqlio.example.org/toolbar/eqlio-toolbar.js" defer></script>
```

or copy `toolbar/dist/eqlio-toolbar.js` to the site and load it from there ([decision 17](decisions.md)). Options go on the script tag:

| Attribute | Effect |
|---|---|
| `data-position="left"` | Puts the button in the bottom left corner instead of the bottom right |
| `data-lang="tr"` | The toolbar's language when the page's `lang` attribute is not one of the supported languages |

The toolbar speaks English, Turkish and German. It takes the language from the page's `lang` attribute (`tr`, `tr-TR`, `de-AT` …), then from `data-lang`, then uses English. The visitor can pick another language in the toolbar; that choice is kept with the other settings.

If the site has a content security policy, `script-src` must allow the script's address. The toolbar's styles are constructed style sheets and CSSOM changes, which a `style-src` policy does not block.

## Settings

| Setting | What changes on the page |
|---|---|
| Text size (100 to 200 %) | Each element's font size is multiplied; sizes are read for every element first and written afterwards, so sizes relative to a parent are not multiplied twice. Content a single-page app adds later is resized too. |
| Letter spacing, word spacing, line height | Three steps each beyond the site's own value. Letter spacing 0.06, 0.12 and 0.2 em; word spacing 0.08, 0.16 and 0.32 em; line height 1.5, 1.8 and 2.2. The second step of letter and word spacing and the first step of line height are the values named in WCAG success criterion 1.4.12. |
| Readable font | A plain sans-serif font from the visitor's own system (Atkinson Hyperlegible if installed, otherwise Verdana, Tahoma, DejaVu Sans or Arial). No font is downloaded. Elements that look like icon fonts keep theirs. |
| Colours: high contrast | White text on black, yellow underlined links, a yellow focus outline; background images are hidden |
| Colours: dark | The page is inverted and pictures, video and frames are turned back, so photos keep their colours |
| Colours: greyscale | The page is shown in shades of grey |
| Highlight links | Links get black underlined text on a yellow background and an outline |
| Stop animations | CSS animations and transitions jump to their end, smooth scrolling stops, videos and audio that play on their own are paused, SVG animations are paused |
| Reading guide | A horizontal bar follows the pointer, and the keyboard focus, to help keep the place in a line |
| Read aloud | See below. The reading speed (0.5 to 2 times) is kept with the other settings. |
| Reset all settings | Everything goes back to the site's own look and the reading speed to normal; the chosen toolbar language is kept |

The page rules sit in their own cascade layer and are marked important, so they win over the site's important rules whatever their specificity. Only inline styles marked important on the site's own elements can still win.

## Read aloud

The toolbar reads the text the visitor has selected on the page or, when nothing is selected, the page's main content (the `main` landmark, else a single `article`, else the body). It uses the browser's own speech synthesis (the Web Speech API); the toolbar loads no voices and calls no speech service.

- Reading starts only when the visitor presses *Start reading*. It never starts on its own, so it does not talk over a screen reader.
- The same button then pauses and resumes; *Stop* ends reading. Both are ordinary buttons, so Tab, Enter and Space work. When the panel is opened again during reading, focus goes straight to the pause button.
- The text is read one sentence at a time, and the sentence being read is highlighted in yellow with the CSS Custom Highlight API, which does not change the page's markup. A sentence that is out of view is scrolled into view. Browsers without that API read without the highlight.
- Each sentence is read in the language of its element's `lang` attribute, or of the page's. The toolbar picks an installed voice for that language, preferring one on the device. If the browser has no voice for a language, the toolbar says so in the panel; the browser may then read that text with another voice.
- Hidden text, form fields, scripts and the toolbar itself are not read. Headings, list items and table cells are read as separate sentences.
- Pausing stops the current sentence and resuming starts it again, because pausing the speech engine itself is unreliable across browsers.
- In browsers without speech synthesis the reading controls are not shown.

Which voices are available depends on the browser and the operating system. Some browsers also offer online voices, which send the text to the browser maker's service. The toolbar prefers a voice on the device; when the only voice for a language is an online voice, the browser uses it.

## Privacy

- Settings are kept only in the visitor's browser, in `localStorage` under `eqlio-toolbar`. When every setting is back to its default the entry is removed.
- No cookies, no tracking, no requests: after the script itself is loaded, the toolbar requests nothing. Reading aloud uses the browser's speech synthesis; see [Read aloud](#read-aloud) for online voices.
- It does not try to detect whether a visitor uses assistive technology.

## What it does not do

- It does not repair the page at run time: it adds no labels, text alternatives, roles or language attributes.
- It does not reach into frames or closed shadow roots of the page.
- Animated GIF images keep playing.
- If the page later changes an element's size class while text size is on, that element keeps the size the toolbar measured until the next change to the page's content.

## The toolbar's own accessibility

The toolbar is checked against WCAG 2.2 AA:

- It lives in a shadow root, so the page's styles do not change it and its styles do not reach the page.
- The button is a named button with `aria-expanded`; the panel is a labelled, non-modal dialog. Opening moves focus to the first setting; Escape and the close button close it and return focus to the button.
- Every control is a native select, radio button or checkbox with a visible label, at least 24 by 24 pixels, with a visible focus indicator that does not depend on the page's colours.
- The panel fits at 320 px wide and scrolls when the window is low. In Windows high contrast (forced colours) it uses the system colours.
- It has no motion of its own, and switches off transitions when the visitor asks for reduced motion.
- After a reset, a status message tells screen reader users what happened.

## Development

```sh
cd toolbar
npm install
npm test                 # unit tests and axe-core in jsdom
npm run build            # dist/eqlio-toolbar.js; fails over 30 KB gzip
npm run check:browser -- ../screenshots   # the directory for screenshots is optional
```

`npm run build` type-checks, bundles `src/` into one minified file with esbuild and writes its size to `dist/size.json`.

`check:browser` serves three test pages from `test-pages/`: a page of fixed HTML (`static.html`), a single-page app that renders and replaces its content with script (`spa.html`), and a page with heavy styles of its own, including a reset on every element, important rules, cascade layers and a small root font size (`heavy.html`). On each, in Chromium, it

- opens the toolbar with Tab and Enter, changes every setting with the keyboard alone, and closes it with Escape and with the close button
- applies every setting on its own, checks the computed styles changed, and checks that the setting is kept after a reload
- runs axe-core on the page without the toolbar and with it (closed, open, every setting, 320 px) and fails on any violation the page did not already have
- checks that the panel fits at 320 px, that nothing but the page and the script was requested, that no cookie was set and that no script error occurred
- reads the page aloud through a stand-in for the speech engine that records what it is asked to say (headless browsers have no voices): it checks that reading does not start on its own, that every sentence goes out in its element's language with a voice for that language (each test page has a passage in another language), that the sentence being read is highlighted, that a selection is read on its own, and that start, pause, resume and stop work with the keyboard
- checks that without speech synthesis the reading controls are left out without a script error, and that with the real engine and no voices installed the visitor is told

It needs Chromium for playwright-core (`npx playwright-core install chromium`). `BROWSER=firefox npm run check:browser` runs the same checks in Firefox (`npx playwright-core install firefox`).
