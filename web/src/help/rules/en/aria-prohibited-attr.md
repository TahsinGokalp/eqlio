---
title: Do not use ARIA attributes that are prohibited for the element
criteria: 4.1.2
---

## What it means

An element uses an ARIA attribute that is explicitly prohibited for its role. The most common case is a name, `aria-label` or `aria-labelledby`, on an element that is not allowed to have one. That includes plain `<div>` and `<span>` elements without a role (their role is `generic`), elements with `role="presentation"` or `role="none"`, and text-level roles such as `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` and `caption`.

Browsers and screen readers handle these attributes inconsistently. Some ignore the label so the text never reaches the user; others read it in place of the content, so the visible text is lost. Either way, the author cannot rely on what is heard.

The check finds the prohibited attribute. It cannot tell what the author meant by it, so you need to decide how to express that information properly.

## Who it affects

- Screen reader users, who may miss the label or miss the content it replaced, depending on their software.
- Braille display users, who face the same inconsistency.
- Voice control users, who cannot rely on the label to target the element.

## How to fix it

1. Ask what the label was meant to do. If it adds information sighted users get from an icon or symbol, put that information in visible text or visually hidden text inside the element.
2. If the element is really an image made of text or symbols, such as a star rating, give it `role="img"` and keep the `aria-label`.
3. If the element is really interactive, use a proper control such as `<button>`, which may be named.
4. If the label duplicates visible text, simply remove it.
5. For `role="none"` or `role="presentation"`, remove the role or the attribute; an element cannot be both hidden from the semantics and named.

## Examples

```html incorrect
<span aria-label="Rating: 4 out of 5">★★★★☆</span>
<p aria-label="Important">Payment is due on the first of the month.</p>
```

```html correct
<span role="img" aria-label="Rating: 4 out of 5">★★★★☆</span>
<p><strong>Important:</strong> Payment is due on the first of the month.</p>
```
