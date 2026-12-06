---
title: Accessibility for developers
summary: Semantic HTML, keyboard use, when to leave ARIA out, forms and focus management.
---

Most barriers are added in code, and most of them can be avoided in code. The browser already gives native elements a role, a name, keyboard behaviour and focus; the work is mostly not to take that away. This guide covers the habits that prevent the issues Eqlio finds most often. Each section links to the rules that check it and to the success criteria behind them.

## Start with the element that already does the job

A `<button>` can be reached with Tab, activated with Enter and Space, and is announced as a button. A `<div>` with a click handler does none of that until you rebuild it by hand, and the rebuilt version is usually incomplete. Use `<a href>` for going somewhere and `<button>` for doing something. Mark up lists as lists, headings as headings, and the page regions with `<header>`, `<nav>`, `<main>` and `<footer>`.

- Give every button and link a name in its text, or in `aria-label` when it shows only an icon.
- Do not put an interactive element inside another one, such as a button inside a link.
- Keep `<li>` inside `<ul>` or `<ol>`, and `<dt>` and `<dd>` inside `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Save</div>
<a href="/cart"><button>Cart</button></a>
```

```html correct
<button type="button" onclick="save()">Save</button>
<a href="/cart">Cart</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Make everything work with the keyboard

Everything a mouse can do, the keyboard must do too, in a sensible order and without getting stuck. Native controls do this for free. Custom widgets need `tabindex="0"` to be reached, key handlers for Enter, Space and the arrow keys where the pattern expects them, and a way out with Escape or Tab.

- Do not use a positive `tabindex`; it breaks the order of the page.
- A scrollable area without focusable content inside needs `tabindex="0"` so the keyboard can scroll it.
- Test it yourself: put the mouse away and go through the page with Tab, Shift+Tab, Enter, Space and Escape.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Activity log">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Use ARIA only where HTML cannot

ARIA changes what assistive technology announces; it does not add behaviour. A wrong role or state is worse than none, because it promises something the element does not do. The first rule of ARIA is not to use it when a native element or attribute exists.

- Do not add a role an element already has, such as `role="button"` on a `<button>`.
- Use only roles, attributes and values that exist, and only on elements that allow them.
- Never hide a focusable element with `aria-hidden="true"`; keyboard users can still reach it, but screen readers say nothing.
- When you use a role, add everything it requires, such as `aria-checked` on `role="checkbox"`, and keep the states up to date in script.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Send me updates</div>
<a href="/help" aria-hidden="true">Help</a>
```

```html correct
<label><input type="checkbox" name="updates"> Send me updates</label>
<a href="/help">Help</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Label every form field

A field needs a visible label tied to it in code, so screen readers announce it and a click on the label moves focus to the field. A placeholder is not a label: it disappears as soon as someone types. Group related radio buttons and checkboxes in a `<fieldset>` with a `<legend>`.

- Connect the label with `<label for>` or by wrapping the field.
- Put hints and error messages next to the field and connect them with `aria-describedby`; set `aria-invalid="true"` on a field with an error.
- Add `autocomplete` with a valid value on fields about the user, such as `email` or `postal-code`.
- Say what went wrong and how to fix it, in text; a red border alone is not enough.

```html incorrect
<input type="email" placeholder="E-mail">
<span class="error">Invalid</span>
```

```html correct
<label for="email">E-mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Enter an e-mail address such as name@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Manage the focus when the page changes

When script changes what is on screen, the keyboard focus has to go somewhere sensible. Otherwise keyboard and screen reader users stay behind on content that is gone, or start again from the top of the page.

- When a dialog opens, move focus into it, keep it there while it is open, and return it to the control that opened it when it closes. The native `<dialog>` element with `showModal()` does most of this.
- After a client-side page change, move focus to the new page's main heading or to `<main>`, and update the document title.
- Give the page a skip link to the main content as its first focusable element.
- Do not let sticky headers, banners or chat buttons cover the focused element.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Delete the project?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Cancel</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
