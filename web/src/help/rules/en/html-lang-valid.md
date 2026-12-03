---
title: Use a valid language code on the html element
criteria: 3.1.1
---

## What it means

The `<html>` element has a `lang` attribute, but its value is not a recognizable language tag. Common causes are a full language name (`lang="english"`), a country code used as if it were a language (`lang="uk"` for English, which actually means Ukrainian), an underscore instead of a hyphen (`lang="en_US"`), or a placeholder left over from a template.

Browsers and screen readers read this value to pick a voice, pronunciation rules and dictionaries. If they cannot make sense of it, they ignore it and fall back to a default, which has the same effect as a missing attribute. A value that is valid but wrong, like `uk`, is worse: the text is read with the rules of another language.

The check verifies that the primary language subtag is a known code. It cannot tell whether that code matches the language of the text, so a person should still confirm the content and the value agree.

## Who it affects

- Screen reader users, who hear the page in the wrong voice or accent.
- People who use read-aloud tools to support reading.
- Braille users, whose braille output depends on the language tables chosen.
- People using automatic translation, which may misidentify the source language.

## How to fix it

1. Replace the value with a valid language tag. The first part is a two- or three-letter language code: `en`, `tr`, `de`, `fr`, `ja`.
2. If you add a region, separate it with a hyphen, not an underscore: `en-US`, `de-AT`, `pt-BR`.
3. Do not use country codes in place of language codes. For example, use `sv` for Swedish (not `se`), `da` for Danish (not `dk`), and `en` for English (not `uk` or `gb`).
4. If the value comes from a server or framework setting, fix it at the source so every page gets the corrected tag.
5. Check the same rules for `lang` attributes on other elements inside the page.

## Examples

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
