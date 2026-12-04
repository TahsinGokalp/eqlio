---
title: Bedienelemente groß genug machen oder Abstand lassen
criteria: 2.5.8
---

## Was das bedeutet

Kleine, dicht beieinanderliegende Bedienelemente werden leicht verfehlt und leicht versehentlich getroffen. Ein Bedienelement muss mindestens 24 × 24 CSS-Pixel groß sein oder genug Abstand haben: Ein Kreis von 24 CSS-Pixeln um seine Mitte darf kein anderes Bedienelement und nicht den Kreis eines anderen kleinen Bedienelements berühren.

Die eigene Regel `target-size` der Regel-Engine misst fokussierbare Bedienelemente wie Links und Schaltflächen. Diese Prüfung misst die anklickbaren Elemente, die die Engine nicht beurteilt, etwa nicht fokussierbare Elemente mit einem Klick-Handler oder einem Zeiger-Cursor, und überlässt ihr jedes Element, das sie beurteilt hat; so wird kein Bedienelement doppelt gezählt. Links in einem Satz, deren Größe die Textzeile vorgibt, und Bedienelemente mit genug Abstand meldet sie nicht.

Ein kleines Bedienelement mit einer Rolle, einem Klick-Handler oder einem Tabindex meldet sie als Fehler. Zur Prüfung bleiben Formularfelder, die der Browser selbst zeichnet (die Ausnahme für Benutzeragenten im Erfolgskriterium), Felder mit einer Beschriftung, die stattdessen angeklickt werden kann, und Elemente, die nur an ihrem Zeiger-Cursor als anklickbar zu erkennen sind. Über die übrigen Ausnahmen, ein anderes ausreichend großes Bedienelement auf derselben Seite mit derselben Funktion und eine notwendige Größe, muss ein Mensch entscheiden.

## Wen es betrifft

- Menschen mit Tremor oder eingeschränkter Feinmotorik.
- Menschen, die einen Touchscreen, einen Kopfzeiger oder andere Zeigegeräte benutzen.
- Alle, die ein Gerät unterwegs benutzen.

## So beheben Sie das

1. Machen Sie Symbolschaltflächen und andere kleine Bedienelemente mindestens 24 × 24 CSS-Pixel groß, zum Beispiel mit `min-width`, `min-height` oder Innenabstand.
2. Lassen Sie zwischen kleinen Bedienelementen so viel Abstand, dass sich ihre 24-Pixel-Kreise nicht berühren.
3. Verwenden Sie echte `button`- und `a`-Elemente statt anklickbarer `div`- oder `span`-Elemente; sie funktionieren auch mit der Tastatur.
4. Machen Sie die Beschriftung von Kontrollkästchen und Optionsfeldern mit einem `label`-Element zum Teil der anklickbaren Fläche.

## Beispiele

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
