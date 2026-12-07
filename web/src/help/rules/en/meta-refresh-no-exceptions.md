---
title: Do not reload or redirect the page on a timer at all
criteria: 2.2.4, 3.2.5
---

## What it means

The page has a `<meta http-equiv="refresh">` element with a delay. After that many seconds the browser reloads the page or sends the user to another address, without the user asking for it.

Level A already reports such a timer when it is shorter than 20 hours. Level AAA allows no exception: interruptions must be up to the user (2.2.4 Interruptions), and the page must change only when the user asks for it (3.2.5 Change on Request). So any refresh with a delay is reported here, however long. A redirect with a delay of zero is not, because it happens before the user starts using the page.

This is a level AAA rule. WCAG does not recommend requiring AAA as a general policy for entire sites, and findings of this rule do not change the score.

## Who it affects

- Screen reader users, who are sent back to the top of the page and must start listening again.
- People who read slowly or need more time, such as people with cognitive or learning disabilities.
- People with motor disabilities, who may need longer to finish a form or reach a link.
- Anyone who is interrupted mid-task and comes back to find the page has changed.

## How to fix it

1. Remove the `<meta http-equiv="refresh">` element.
2. If the page has moved, use a server-side redirect (an HTTP 301 or 302 response) instead of a timed one.
3. If the content needs updating, give the user a visible control to update it, or update only the part that changed when the user turns automatic updates on.

The check only looks at the `<meta>` element. Timers started by scripts are not found, so review those by hand.

## Examples

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Daily menu</title>
</head>
```

```html correct
<head>
  <title>Daily menu</title>
</head>
<body>
  <button type="button" id="refresh-menu">Show the latest menu</button>
</body>
```
