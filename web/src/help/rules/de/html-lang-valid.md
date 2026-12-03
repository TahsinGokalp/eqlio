---
title: Verwenden Sie am html-Element einen gültigen Sprachcode
criteria: 3.1.1
---

## Was das bedeutet

Das `<html>`-Element hat ein `lang`-Attribut, aber sein Wert ist kein erkennbares Sprach-Tag. Häufige Ursachen sind ein ausgeschriebener Sprachname (`lang="english"`), ein Ländercode, der wie ein Sprachcode verwendet wird (`lang="uk"` für Englisch, was tatsächlich Ukrainisch bedeutet), ein Unterstrich statt eines Bindestrichs (`lang="en_US"`) oder ein Platzhalter, der aus einer Vorlage übrig geblieben ist.

Browser und Screenreader lesen diesen Wert, um eine Stimme, Ausspracheregeln und Wörterbücher auszuwählen. Können sie nichts damit anfangen, ignorieren sie ihn und greifen auf eine Voreinstellung zurück; das wirkt sich genauso aus wie ein fehlendes Attribut. Ein gültiger, aber falscher Wert wie `uk` ist noch schlimmer: Der Text wird mit den Regeln einer anderen Sprache vorgelesen.

Die Prüfung stellt fest, ob der primäre Sprachcode bekannt ist. Ob dieser Code zur Sprache des Textes passt, erkennt sie nicht; ein Mensch sollte daher bestätigen, dass Inhalt und Wert übereinstimmen.

## Wen es betrifft

- Screenreader-Nutzer, die die Seite mit der falschen Stimme oder dem falschen Akzent hören.
- Menschen, die Vorlesefunktionen als Lesehilfe nutzen.
- Nutzer einer Braillezeile, deren Braille-Ausgabe von den gewählten Sprachtabellen abhängt.
- Menschen, die automatische Übersetzung nutzen, die die Ausgangssprache dann falsch erkennen kann.

## So beheben Sie das

1. Ersetzen Sie den Wert durch ein gültiges Sprach-Tag. Der erste Teil ist ein Sprachcode aus zwei oder drei Buchstaben: `en`, `tr`, `de`, `fr`, `ja`.
2. Trennen Sie eine Region mit einem Bindestrich ab, nicht mit einem Unterstrich: `en-US`, `de-AT`, `pt-BR`.
3. Verwenden Sie keine Ländercodes anstelle von Sprachcodes. Nehmen Sie zum Beispiel `sv` für Schwedisch (nicht `se`), `da` für Dänisch (nicht `dk`) und `en` für Englisch (nicht `uk` oder `gb`).
4. Kommt der Wert aus einer Einstellung des Servers oder Frameworks, korrigieren Sie ihn dort, damit jede Seite das richtige Tag erhält.
5. Prüfen Sie `lang`-Attribute an anderen Elementen der Seite nach denselben Regeln.

## Beispiele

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
