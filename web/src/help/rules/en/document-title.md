---
title: Give every page a title
criteria: 2.4.2
---

## What it means

The page has no `<title>` element in its `<head>`, or the title is empty. The title is the first thing a screen reader announces when a page loads, and it is the text shown on browser tabs, in history, bookmarks and search results.

Without it, people cannot tell which page they have landed on or tell open tabs apart. Browsers fall back to the address, which is rarely helpful.

The automated check confirms that a non-empty title exists. It cannot tell whether the title describes the page. A title such as "Untitled", "Home" on every page, or the same site name everywhere passes the check but still leaves users guessing. In single-page applications, also check that the title changes when the view changes.

## Who it affects

- Screen reader users, who hear the title first and use it to confirm where they are.
- People with cognitive or memory disabilities, who rely on clear titles to keep track of tabs and pages.
- People with many tabs open, including keyboard and magnifier users, who switch between them by title.

## How to fix it

1. Add one `<title>` element inside `<head>` on every page.
2. Describe the page's own content first, then the site name: "Order history – Northwind Bakery".
3. Make each title unique within the site, so pages can be told apart in history and bookmarks.
4. Include important state where it helps, such as "Error: Checkout" after a failed submission, or the step number in a multi-step form.
5. In a single-page application, update `document.title` whenever the view changes.
6. Keep titles concise; tabs and search results cut long titles short.

## Examples

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Order history – Northwind Bakery</title>
</head>
```
