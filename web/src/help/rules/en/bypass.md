---
title: Provide a way to skip repeated content
criteria: 2.4.1
---

## What it means

The page offers no way to jump past blocks that repeat on every page, such as the site header and main navigation. The check looks for at least one of: a `<main>` landmark (or `role="main"`), a skip link that points to the main content, or headings that mark where sections start. It found none of them.

Without these, a keyboard user has to tab through every menu item on every page before reaching the content, and a screen reader user has no quick way to jump to where the page really begins.

The automated check can only confirm that one of these mechanisms exists. It cannot tell whether a skip link actually works, whether the `<main>` element wraps the right content, or whether headings are placed sensibly. Test them by hand.

## Who it affects

- Keyboard users, who may need dozens of key presses to get past the navigation on each page.
- Screen reader users, who rely on landmarks and headings to move around a page.
- People with motor disabilities who use switches or other slow input methods, for whom every extra step is costly.

## How to fix it

1. Wrap the main content of each page in a single `<main>` element.
2. Use `<header>`, `<nav>` and `<footer>` for the other regions, so assistive technology can list them as landmarks.
3. Add a "Skip to main content" link as the first focusable element. It may be hidden until it receives focus, but it must become visible then.
4. Point the skip link at the `id` of the main content, and check that focus actually moves there when it is used.
5. Give the main content a heading, usually an `<h1>`, so heading navigation also works.

## Examples

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Order history</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Skip to main content</a>
  <header><nav aria-label="Main">...</nav></header>
  <main id="main"><h1>Order history</h1>...</main>
</body>
```
