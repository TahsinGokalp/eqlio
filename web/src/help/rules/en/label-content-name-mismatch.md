---
title: Include the visible label in the control's accessible name
criteria: 2.5.3
---

## What it means

A link, button or other control shows text on screen, but its accessible name does not contain that text. This usually happens when an `aria-label` or `aria-labelledby` replaces the visible words with something different. For example, a button reads "Send" on screen but has `aria-label="Submit form"`.

Speech recognition users activate controls by saying what they see: "click Send". If "Send" is not part of the name, the command fails or the software has to fall back to slower methods such as numbered overlays. Screen reader users who can see the screen also get confused when they hear something different from what is shown.

The check compares the visible text with the accessible name and flags cases where the visible text is missing from the name. It cannot always handle icons, abbreviations or symbols that are spoken differently, so borderline cases need a person to judge them.

## Who it affects

- People who control the computer by voice, often because of motor impairments or repetitive strain injury.
- Screen reader users with some vision, who hear one label and see another.
- People with cognitive disabilities, for whom mismatched labels add confusion.

## How to fix it

1. Make the accessible name start with the visible text, word for word. "Send" can become "Send message", but not "Submit".
2. If extra context is needed, add it after the visible words, or put it in visually hidden text next to them instead of overriding the whole name.
3. Remove `aria-label` when the visible text alone is already a good name; the element then takes its name from its content.
4. Keep the same word order and spelling. Punctuation and letter case do not matter much, but changing the words does.
5. Treat text that is only an icon or symbol separately; the rule mainly applies to real words shown on screen.

## Examples

```html incorrect
<button aria-label="Submit form">Send</button>
<a href="/news" aria-label="Latest updates">Read more news</a>
```

```html correct
<button>Send</button>
<a href="/news" aria-label="Read more news about product releases">Read more news</a>
```
