---
title: State the language of the page on the html element
criteria: 3.1.1
---

## What it means

The `<html>` element has no `lang` attribute, or it is empty. Without it, browsers and assistive technology have to guess which language the page is written in. Screen readers usually fall back to the user's default voice, so a German page may be read aloud with English pronunciation rules and become hard or impossible to understand.

The language setting also affects other things: which hyphenation and spell-check dictionaries apply, how translation tools treat the page, and which font glyphs are chosen for some scripts.

The check only confirms that a `lang` value is present. It cannot tell whether the value matches the language the text is actually written in; a person who knows the content should confirm that.

## Who it affects

- Screen reader users, who need the right voice and pronunciation rules to understand the text.
- People who use text-to-speech or read-aloud tools for reading support, including many people with dyslexia.
- People who rely on automatic translation, which works better when the source language is known.
- Braille display users, since braille translation tables depend on the language.

## How to fix it

1. Add a `lang` attribute to the `<html>` element with the main language of the page, such as `lang="en"`, `lang="tr"` or `lang="de"`.
2. Use a valid language tag. A region subtag is optional (`en-GB`, `pt-BR`); add it only when the regional variant matters.
3. In a site that serves several languages, set the value per page from the same source that picks the content language, so it never gets out of sync.
4. For passages in a different language inside the page, add `lang` to the element that wraps them, for example `<blockquote lang="fr">`.
5. Make sure single-page applications update the attribute when the user switches language without a page reload.

## Examples

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="en">
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```
