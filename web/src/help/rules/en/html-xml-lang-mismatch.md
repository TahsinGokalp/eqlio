---
title: Make lang and xml:lang name the same language
criteria: 3.1.1
---

## What it means

The `<html>` element has both a `lang` and an `xml:lang` attribute, and they name different base languages, for example `lang="en"` and `xml:lang="fr"`. The `xml:lang` attribute is a leftover from XHTML. Some tools read one attribute and some read the other, so a mismatch means different software can treat the page as different languages.

For a screen reader, that can mean the page is spoken with the wrong voice and pronunciation. For a translation tool or a search engine, it can mean the wrong source language is assumed. The contradiction itself is the problem: there is no reliable way to know which value will win.

The check compares only the primary language subtags. `lang="en-US"` with `xml:lang="en-GB"` is not flagged, because both are English. A person still needs to confirm that the agreed language is the one the page is written in.

## Who it affects

- Screen reader users, who may hear the text with the wrong language rules.
- People who use text-to-speech or read-aloud tools.
- Braille display users, since braille output depends on the language.
- People who rely on automatic translation.

## How to fix it

1. Decide which language the page is actually written in.
2. Set both attributes to that language, or simply remove `xml:lang`. Pages served as normal HTML do not need it.
3. If the page is served as XHTML (`application/xhtml+xml`), keep both attributes and give them the same value.
4. Find where the two values come from. Often one is hard-coded in a template while the other follows the site's language setting; make both follow the same setting.
5. Check other elements on the page that carry both attributes, since the same mismatch can appear there.

## Examples

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
