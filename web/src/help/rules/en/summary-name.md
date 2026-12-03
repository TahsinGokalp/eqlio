---
title: Give each expandable section summary visible text
criteria: 4.1.2
---

## What it means

A `<summary>` element, the clickable heading of a `<details>` section, has no text that assistive technology can read. It may hold only an icon, an image without a text alternative, or nothing at all.

The `<summary>` works as a button that opens and closes the section. Without a name, a screen reader announces an expandable control but cannot say what it opens, so the user has to open every section to find out what is inside.

## Who it affects

- Screen reader users, who hear a control with no name.
- Voice control users, who have nothing to say to activate the control.
- Sighted users, when an unexplained icon is all they see.

## How to fix it

1. Put short, visible text inside the `<summary>` that says what the section contains, such as "Shipping costs".
2. If the `<summary>` holds an image, give the image a text alternative, for example an `alt` on `<img>`.
3. If an icon is only decoration next to the text, hide it with `aria-hidden="true"`.
4. Only when visible text is not possible, add `aria-label` to the `<summary>`; visible text is clearer for everyone.
5. Make sure each summary on the page is distinct, so people can tell the sections apart.

The check can tell whether the `<summary>` has a name. Whether that name describes the hidden content is up to a person.

## Examples

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Orders over 50 euros ship for free.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Shipping costs</summary>
  <p>Orders over 50 euros ship for free.</p>
</details>
```
