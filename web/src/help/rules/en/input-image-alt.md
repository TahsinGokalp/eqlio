---
title: Give image buttons alternative text that says what they do
criteria: 1.1.1, 4.1.2
---

## What it means

An `<input type="image">` has no text alternative. This kind of input is a submit button drawn with a picture, so the picture is the only label it has. Without an `alt` attribute (or an `aria-label` or `aria-labelledby`), assistive technology has nothing to announce except "button", or it reads out the image file name.

Because the image acts as a button, its alternative text should describe the action, not the picture. A magnifying glass icon should be announced as "Search", not "Magnifying glass".

The check can find a missing or empty alternative. It cannot judge whether the text matches what the button actually does, so a person should review it.

## Who it affects

- Blind and low-vision people using a screen reader or braille display.
- Voice control users, who need a name to say to activate the button.
- People who browse with images turned off, or whose images fail to load, who would otherwise see an empty control.
- People with cognitive disabilities who benefit from a clear action word.

## How to fix it

1. Add an `alt` attribute to every `<input type="image">`.
2. Write the action the button performs: "Search", "Sign in", "Go to checkout".
3. If the image contains text, include that text in `alt`.
4. Do not use `alt=""`. Unlike a decorative image, an image button always needs a name, because it is a control.
5. Consider using a `<button type="submit">` with an `<img>` or inline SVG inside it; it is easier to style and to label.

## Examples

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Search terms">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Search terms">
  <input type="image" src="/icons/magnifier.svg" alt="Search">
</form>
```
