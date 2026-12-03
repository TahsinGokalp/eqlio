---
title: Replace deprecated ARIA roles with current ones
criteria: 4.1.2
---

## What it means

An element uses a `role` value that the ARIA specifications have deprecated. Deprecated roles are still listed for backward compatibility, but authors are told not to use them, and browsers and assistive technology may stop supporting them or may never have supported them well. Examples include `directory`, and the digital publishing roles `doc-biblioentry` and `doc-endnote`.

A deprecated role may be announced as something vague, or dropped so the element is treated as if it had no role. Either way the structure the author intended, such as a list of entries, is not reliably conveyed.

The check recognizes roles that are deprecated in the specifications it knows. A role may become deprecated in a later version, so it is worth checking the current specification when you build new components.

## Who it affects

- Screen reader users, who may not hear that a set of items is a list or how many items it contains.
- Braille display users, who lose the same structural cues.
- People who navigate by element type, such as jumping from list to list.

## How to fix it

1. For `role="directory"`, use a plain list instead: an `<ul>` or `<ol>` with `<li>` items, or `role="list"` and `role="listitem"` if you cannot use native elements.
2. For `doc-endnote` items, remove the role from each note and place the notes as list items inside a list within the container marked `role="doc-endnotes"`.
3. For `doc-biblioentry` items, do the same inside a container marked `role="doc-bibliography"`: list items inside a list.
4. If a role was added only for styling or scripting hooks, use a class or data attribute instead.
5. Check the result with a screen reader to confirm the list and its item count are announced.

## Examples

```html incorrect
<ul role="directory">
  <li><a href="#intro">Introduction</a></li>
  <li><a href="#setup">Setup</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Introduction</a></li>
  <li><a href="#setup">Setup</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Survey data from 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Survey data from 2024.</li>
  </ol>
</section>
```
