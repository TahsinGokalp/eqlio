---
title: Verwenden Sie gültige Sprachcodes für Teile der Seite
criteria: 3.1.2
---

## Was das bedeutet

Ein Element innerhalb der Seite hat ein `lang`-Attribut, dessen Wert kein anerkannter Sprachcode ist, etwa `lang="english"`, `lang="fr_FR"` oder ein erfundener Code. Das Attribut `lang` teilt Software mit, in welcher Sprache ein Abschnitt geschrieben ist.

Screenreader wechseln damit zur richtigen Stimme und Aussprache. Bei einem ungültigen Code lesen sie in der Hauptsprache der Seite weiter; ein französisches Zitat, das mit deutschen Regeln vorgelesen wird, ist dann schwer oder gar nicht zu verstehen. Browser nutzen die Sprache außerdem für Silbentrennung, Rechtschreibprüfung und Übersetzung.

## Wen es betrifft

- Screenreader-Nutzer, die fremdsprachige Abschnitte falsch ausgesprochen hören.
- Braille-Nutzer, deren Braillezeile unter Umständen die falschen Kurzschriftregeln verwendet.
- Menschen, die Übersetzungswerkzeuge oder Sprachausgabe nutzen.
- Menschen, die für die Lesbarkeit auf korrekte Silbentrennung und Schriftwahl angewiesen sind.

## So beheben Sie das

1. Ersetzen Sie den Wert durch ein gültiges Sprach-Tag: einen Sprachcode aus zwei oder drei Buchstaben wie `fr`, `de` oder `tr`.
2. Brauchen Sie eine Region, hängen Sie sie nach einem Bindestrich an, etwa `en-GB` oder `pt-BR`. Verwenden Sie einen Bindestrich, keinen Unterstrich.
3. Entfernen Sie leere oder bedeutungslose `lang`-Attribute, statt zu raten.
4. Kennzeichnen Sie nur Abschnitte, die wirklich in einer anderen Sprache sind. Namen und Wörter, die in die Hauptsprache übernommen wurden, brauchen meist kein eigenes `lang`.
5. Stellen Sie sicher, dass auch das `<html>`-Element ein gültiges `lang` hat; das prüft eine eigene Regel.

Die Prüfung stellt fest, ob der Code gültig ist. Ob er zur tatsächlichen Sprache des Textes passt, erkennt sie nicht; das sollte ein Mensch prüfen.

## Beispiele

```html incorrect
<p>Wie man in Paris sagt: <span lang="french">c'est la vie</span>.</p>
<blockquote lang="en_GB">Practice makes perfect.</blockquote>
```

```html correct
<p>Wie man in Paris sagt: <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="en-GB">Practice makes perfect.</blockquote>
```
