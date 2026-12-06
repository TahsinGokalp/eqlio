# Colour contrast tool

**Colour contrast** in the side menu checks a palette before it reaches a page. It is open to every role. The colours are worked out in the browser: typing, the results, the link and the downloads send nothing to the server. Only taking in colours from a scan asks the server, and only for that project's colours.

## Entering colours

The box takes one or more colours per line: `#rgb`, `#rrggbb` (and the forms with alpha), `rgb()`/`rgba()` and `hsl()`/`hsla()` in the comma or space syntax. CSS custom properties pasted from a style sheet (`--brand: #1d4ed8;`) keep their names; selectors and braces around them are skipped. Up to 12 colours are compared, each once. Transparency is left out: each colour is checked as if it were opaque, and the page says so. Entries that hold no readable colour are listed by name.

## Contrast

Every pair is a cell of a table whose rows are text colours and columns background colours, with row and column headers and a caption, so a screen reader announces the colours of each cell. Each cell gives the contrast ratio and, in words, whether it passes for normal text (4.5:1), large text (3:1) and interface components and graphics (3:1), the WCAG 2.2 level AA minimums of 1.4.3 and 1.4.11. The ratio is cut to two decimals, not rounded, so a pair at 4.499:1 reads 4.49:1. The table scrolls sideways inside its box on narrow screens.

A pair that fails for normal text gets the nearest tone of its text colour that passes on that background: the same OKLCH hue and chroma, as far as sRGB allows, with the lightness moved as little as possible, darker or lighter. **Use this tone** replaces the colour in the palette.

## Colour vision

The palette, and an example interface drawn from it (the lightest colour as the page, the darkest as text, the next ones as a link, a button and markers), are shown with typical colour vision and with protanopia, deuteranopia and tritanopia (the full-strength matrices of Machado, Oliveira and Fernandes, 2009, applied in linear RGB) and without colour vision (relative luminance as grey). Pairs whose simulated colours are less than 0.06 apart in OKLab (ΔE OK) are listed under each view as hard to tell apart. The simulations are models, not people; the page says so.

## Colours from a scan

The scanner keeps the text and background colours the rule engine measured for each `color-contrast` and `color-contrast-enhanced` finding (`ScanIssue.ForegroundColor`, `BackgroundColor`; findings stored before this have none). `GET /api/projects/{id}/contrast-colors` lists the distinct pairs of the failures (not the undecided results) in the project's latest finished scan, the most frequent first, up to 50. On the tool, **Choose a project** loads the projects; the project page links to the tool with `?project=<id>`, which takes the colours in at once. New colours are added to the palette until it is full.

## Sharing and export

The page's address holds the palette (`?c=--brand:1d4ed8&c=ffffff`), so a copied link opens the same palette. **Download as JSON** gives the colours and the result of every pair; **Download as CSS** gives a `:root` block of custom properties (unnamed colours become `--color-1`, `--color-2` …). Both files are made in the browser as `data:` links.
