---
title: Do not reload or redirect the page on a timer
criteria: 2.2.1
---

## What it means

The page has a `<meta http-equiv="refresh">` element with a delay. After that many seconds the browser reloads the page or sends the user to another address, and the user has no way to stop it, slow it down or ask for more time.

A timed change like this can pull the page away while someone is still reading or filling in a form. Their place on the page is lost, and anything they typed may be gone. A redirect with a delay of zero is not reported, because it happens before the user starts using the page. Delays of 20 hours or more are also left alone, because the time limit is long enough not to get in anyone's way.

## Who it affects

- Screen reader users, who are sent back to the top of the page and must start listening again.
- People who read slowly or need more time, such as people with cognitive or learning disabilities.
- People with motor disabilities, who may need longer to finish a form or reach a link.
- Anyone who is interrupted mid-task and comes back to find the page has changed.

## How to fix it

1. Remove the `<meta http-equiv="refresh">` element.
2. If the page has moved, use a server-side redirect (an HTTP 301 or 302 response) instead of a timed one.
3. If the content needs updating, update only the part that changed with a script, and announce the change politely rather than reloading the whole page.
4. If a reload is really needed, give the user a visible control to reload, or let them turn the automatic refresh off, extend it, or set a longer interval before it starts.
5. If you show a "you will be redirected" notice, also give a link the user can follow when they are ready.

The check only looks at the `<meta>` element. Timers started by scripts are not found, so review those by hand.

## Examples

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Live scores</title>
</head>
```

```html correct
<head>
  <title>Live scores</title>
</head>
<body>
  <button type="button" id="refresh-scores">Refresh scores</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>This page has moved. <a href="/new-location">Go to the new page</a>.</p>
```
