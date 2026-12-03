---
title: Use valid language codes for parts of the page
criteria: 3.1.2
---

## What it means

An element inside the page has a `lang` attribute whose value is not a recognized language code, such as `lang="english"`, `lang="fr_FR"` or a made-up code. The `lang` attribute tells software which language a passage is in.

Screen readers use it to switch to the right voice and pronunciation. With an invalid code they keep reading in the page's main language, so a French quote read with English rules can be hard or impossible to understand. Browsers also use the language for hyphenation, spell checking and translation.

## Who it affects

- Screen reader users, who hear foreign-language passages mispronounced.
- Braille users, whose display may use the wrong contraction rules.
- People who use translation tools or text-to-speech features.
- People who rely on correct hyphenation and font choice for readability.

## How to fix it

1. Replace the value with a valid language tag: a two- or three-letter language code such as `fr`, `de` or `tr`.
2. If you need a region, add it after a hyphen, such as `en-GB` or `pt-BR`. Use a hyphen, not an underscore.
3. Remove `lang` attributes that are empty or meaningless rather than guessing.
4. Mark only passages that really are in another language. Names and words that have been adopted into the main language usually do not need their own `lang`.
5. Make sure the `<html>` element has a valid `lang` too; that is checked by a separate rule.

The check confirms that the code is valid. It cannot tell whether it matches the actual language of the text, so a person should check that.

## Examples

```html incorrect
<p>As they say in Paris, <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>As they say in Paris, <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
