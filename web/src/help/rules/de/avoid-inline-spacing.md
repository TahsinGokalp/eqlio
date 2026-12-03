---
title: Lassen Sie Nutzende die Textabstände aus Inline-Styles überschreiben
criteria: 1.4.12
---

## Was das bedeutet

Ein Element legt `line-height`, `letter-spacing` oder `word-spacing` in seinem `style`-Attribut fest und kennzeichnet den Wert mit `!important`. Inline-Styles mit `!important` setzen sich gegen fast jedes Benutzer-Stylesheet, jede Browsererweiterung und jedes Lesewerkzeug durch. Menschen, die größere Abstände brauchen, um bequem lesen zu können, können sie bei diesem Text also nicht ändern.

WCAG erwartet, dass Nutzende den Zeilenabstand auf das 1,5-Fache der Schriftgröße, den Absatzabstand auf das 2-Fache, den Zeichenabstand auf das 0,12-Fache und den Wortabstand auf das 0,16-Fache erhöhen können, ohne dass Inhalte oder Funktionen verloren gehen. Das geht nur, wenn die Seite die Werte nicht festschreibt.

Die automatische Prüfung betrachtet nur `style`-Attribute im HTML. `!important`-Regeln in Ihren Stylesheets sieht sie nicht, und sie testet nicht, ob sich Text überlappt oder abgeschnitten wird, wenn die Abstände wachsen. Prüfen Sie die ganze Seite mit einem Bookmarklet für Textabstände oder einem Benutzer-Stylesheet.

## Wen es betrifft

- Menschen mit Legasthenie, die oft leichter lesen, wenn zwischen Buchstaben, Wörtern und Zeilen mehr Platz ist.
- Sehbehinderte Menschen, die größere Abstände womöglich mit Zoom kombinieren.
- Menschen mit kognitiven Beeinträchtigungen, die von weniger gedrängtem Text profitieren.

## So beheben Sie das

1. Entfernen Sie `!important` aus Inline-Deklarationen für `line-height`, `letter-spacing` und `word-spacing`.
2. Noch besser: Verschieben Sie die Abstände in Ihr Stylesheet, wo sie sich leichter pflegen und überschreiben lassen.
3. Vermeiden Sie feste Höhen bei Containern mit Text, damit Zeilen umbrechen und der Container wachsen kann, wenn die Abstände zunehmen.
4. Vermeiden Sie `overflow: hidden` bei Textcontainern, solange Sie nicht sicher sind, dass der Inhalt auch mit größeren Abständen hineinpasst.
5. Testen Sie mit den oben genannten Abstandswerten und prüfen Sie, dass kein Text abgeschnitten, überlappt oder verborgen wird.

## Beispiele

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  Die Lieferung dauert drei bis fünf Werktage.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  Die Lieferung dauert drei bis fünf Werktage.
</p>
```
