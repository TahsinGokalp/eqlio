# Visitor toolbar

The visitor toolbar lets a visitor change how a site is shown to them: text size, spacing, a readable font, colour modes, link highlighting, stopping animations, a reading guide and reading aloud. It is a comfort feature. It does not fix a site's accessibility issues and does not make a site conformant; it changes only the look, for the visitor who asked for it ([decision 8](decisions.md)).

When a project has recorded sign-language videos, the toolbar also offers those that belong to the page, in a player window the visitor can move and resize ([Sign language](#sign-language)).

It is one script without dependencies, in `toolbar/`, apart from the rest of Eqlio.

## Adding it to a site

The project page in Eqlio has a *Visitor toolbar* section. There you choose where the button sits, its colour, the toolbar's language and which settings it offers, and copy the embed code. The settings are part of the code as `data-` attributes, so the toolbar never asks Eqlio for them; copy the code again after changing them. There are two ways to use it ([decision 17](decisions.md)).

### From an Eqlio installation

```html
<script src="https://eqlio.example.org/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js"
  integrity="sha384-…"
  crossorigin="anonymous" defer
  data-position="right" data-color="#1d4ed8" data-lang="en"></script>
```

- The address holds the toolbar's version and a short hash of the file. It never changes its content, so it is sent with `Cache-Control: public, max-age=31536000, immutable`.
- `integrity` is the file's Subresource Integrity value: the browser refuses the file if it differs. Because of `crossorigin="anonymous"`, the browser fetches it without cookies, and the installation answers with `Access-Control-Allow-Origin: *`, which the integrity check needs. The file is sent as `text/javascript; charset=utf-8` with `X-Content-Type-Options: nosniff` and `Cross-Origin-Resource-Policy: cross-origin`. No session is needed and no cookie is set.
- An address with an older version answers 404. **After Eqlio is upgraded, copy the embed code again**; until then, sites with the old code show no toolbar.
- The address starts with the installation's public address, `PublicUrl` (`EQLIO_PUBLIC_URL` in Compose, see [install.md](install.md#settings)). Without it, the code uses the address the interface was opened at, which may be an internal one.
- Visitors' browsers load the file straight from that address, so it must be reachable from the internet for a public site. Chromium-based browsers refuse to load a script from a private address (an intranet installation) into a page from a public one; for a public site served by an installation on an internal network, host the file on the site itself (below).
- `/toolbar/eqlio-toolbar.js` always serves the current file, cached for an hour. It cannot be used with an integrity value, because its content changes with upgrades.

The API image carries the built file. When the API runs outside Docker, `Toolbar:ScriptPath` names the file (relative to the API's content root; the development settings point at `toolbar/dist/eqlio-toolbar.js`). Without the file the project page says that there is no code to show. `GET /api/toolbar` returns the versioned address, the integrity value, the size and the public address.

### Hosted on the site itself

Download the file from the project page (or build it: `toolbar/dist/eqlio-toolbar.js`), put it on the site and load it from there:

```html
<script src="/eqlio-toolbar.js" integrity="sha384-…" defer
  data-position="right" data-color="#1d4ed8" data-lang="en"></script>
```

Change `src` to where you put the file. The toolbar then makes no request to Eqlio at all and keeps working when the installation is switched off or gone. To update it, download the file again and copy the new code.

### Options

| Attribute | Effect |
|---|---|
| `data-position="left"` | Puts the button in the bottom left corner instead of the bottom right |
| `data-color="#0f766e"` | The colour of the button, the reading buttons, the reset button, focus outlines and checkboxes. It must reach 4.5:1 against white, because white text sits on it and it is used as text on white; a colour that does not is ignored and the default `#1d4ed8` is used. The project page measures the colour and refuses to save one that is too light. |
| `data-lang="tr"` | The toolbar's language when the page's `lang` attribute is not one of the supported languages |
| `data-sign-language="https://eqlio.example.org/sign-language/<project>/manifest.json"` | The list of the project's sign-language videos; the panel offers those that belong to the page ([below](#sign-language)). The project page adds it to the code when the project has videos. |
| `data-toolbar="off"` | Shows no toolbar, only the sign-language players the page places itself ([sign-language.md](sign-language.md#the-embeddable-player)) |
| `data-features="text spacing read"` | Only these settings are offered: `text`, `spacing` (letter, word and line spacing), `font`, `colors`, `links`, `motion`, `guide`, `read`. All of them when the attribute is missing. A setting that is left out stays off, even if the visitor turned it on before. The language choice and reset are always offered. |

The toolbar speaks English, Turkish, German, French, Spanish, Italian, Dutch, Portuguese and Polish. It takes the language from the page's `lang` attribute (`tr`, `tr-TR`, `de-AT` …), then from `data-lang`, then uses English. The visitor can pick another language in the toolbar; that choice is kept with the other settings.

If the site has a content security policy, `script-src` must allow the script's address. The toolbar's styles are constructed style sheets and CSSOM changes, which a `style-src` policy does not block.

The toolbar does not make a site conform to any standard; the project page says so next to the embed code.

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

## Sign language

With `data-sign-language`, the toolbar reads the list of the project's recorded sign-language videos once per page load and offers, at the top of the panel under **Sign language**, the videos that belong to the page: one bound to the page, one bound to a section of it whose heading or element is on the page, one bound to a document the page links to, and one bound to a video on the page. On a page without such a video the panel has no sign-language part and nothing changes. Single-page apps are followed: when the address or the content changes, the toolbar looks again. Uploading and binding the videos is described in [sign-language.md](sign-language.md).

A button opens the video in a window over the page:

- The window is a labelled, non-modal dialog. It opens in the bottom corner away from the toolbar button with focus on its move button; Escape and its close button close it and return focus to where it was opened.
- The video never plays by itself: no `autoplay`, no loop, and only the metadata is loaded until the visitor presses **Play**. The controls are native buttons and selects: play and pause, speed (0.5 to 2 times), quality when smaller copies exist, and full screen where the browser allows it. The written text is under a disclosure below the video, and the interpreter is named when they want to be.
- The window can be dragged by its move button and resized by its size button. Without dragging, the arrow keys on those buttons move or resize it by 16 pixels (64 with Shift), and a press on them steps to the next corner or size, so one pointer without dragging also works. The window stays inside the viewport and at least 240 pixels wide, and fits at 320 pixels.
- A video bound to a video of the page plays, pauses, seeks and changes speed with it once the window is open.
- The window has no motion of its own; with reduced motion asked for, nothing in it is animated. In the dark colour mode it is turned back like pictures, so the video keeps its colours. Its styles are in a shadow root, like the toolbar's.
- The video carries the sign language's code as its `lang`.

The same player is used on its own in pages that place it, and in the embeddable player page ([sign-language.md](sign-language.md#the-embeddable-player)).

## Privacy

- Settings are kept only in the visitor's browser, in `localStorage` under `eqlio-toolbar`. When every setting is back to its default the entry is removed.
- No cookies, no tracking, no requests: after the script itself is loaded, the toolbar requests nothing, unless the site names a list of sign-language videos. Then it loads that list, without cookies and without a referrer, and a video's file when the visitor opens it, from the addresses the site chose: an Eqlio installation or the site itself. It never asks a third-party service. Eqlio collects no usage statistics, neither in the toolbar nor when it serves the script, the list or the videos. Reading aloud uses the browser's speech synthesis; see [Read aloud](#read-aloud) for online voices.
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

and on a page with sign-language videos (`sign.html`, `signless.html`, `signembed.html`, with a list and a short video served by the check) it checks that the panel offers the page, section, document and video bindings and that a page without one has none; that the player window is used with the keyboard alone (open, move and resize with the arrow keys and with a press, Tab through every control, play and pause, speed, the written text, Escape back to the toolbar), can be dragged, does not play by itself and has no animation with reduced motion; that it plays along with the page's video; that it is turned back in dark mode and fits at 320 px; that axe finds nothing new with it open; that a placed player shows without the toolbar; and that nothing but the site's own pages, script, list and video was requested. `ONLY=sign` runs only these checks.

`check:embed` checks the embed code on a page of another origin. For the self-hosted copy it loads `dist/eqlio-toolbar.js` with its integrity value and every `data-` option, checks that each option took effect, and fails if anything outside the page's origin is requested. With `--hosted <file>` it also loads the script tag copied from a project page (save it to a file) from the installation, and checks that a changed integrity value makes the browser refuse the script:

```sh
npm run check:embed                                  # self-hosted copy
node scripts/embed-check.mjs --hosted embed.html     # also the code from a running installation
```

It needs Chromium for playwright-core (`npx playwright-core install chromium`). `BROWSER=firefox npm run check:browser` runs the same checks in Firefox (`npx playwright-core install firefox`).
