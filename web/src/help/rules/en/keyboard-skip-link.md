---
title: Start the page with a skip link that works
criteria: 2.4.1
---

## What it means

A skip link lets keyboard users jump past the header and navigation that repeat on every page and go straight to the main content. It is usually the first link on the page, hidden until it receives focus.

During the scan a real browser presses Tab through the page. The check reports a failure when one of the first three Tab stops is a link to a place on the same page, but its target does not exist or following it does not move the focus there. It reports the page for review when there is no such link among the first stops and at least five stops come before the main content, or ten on a page without a `<main>` landmark.

A page without a skip link may still let people bypass the repeated blocks with landmarks and headings, which screen reader users can jump between. The check cannot judge whether that is enough, so a person decides for the pages reported for review.

## Who it affects

- Keyboard users, who would otherwise press Tab through the whole navigation on every page.
- People who use switch devices or other slow input methods, for whom every extra step is costly.
- Screen magnifier users, who may not see where the main content starts.

## How to fix it

1. Make a "Skip to main content" link the first focusable element on the page.
2. Point it at the `id` of the main content, for example `href="#main"` and `<main id="main">`.
3. If following the link does not move the focus in every browser, add `tabindex="-1"` to the target.
4. The link may be hidden until it receives focus, but it must become visible then.
5. Follow the link with the keyboard and check that the next Tab press goes to the first element in the main content.

## Examples

```html incorrect
<a href="#content" class="skip-link">Skip to main content</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Skip to main content</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
