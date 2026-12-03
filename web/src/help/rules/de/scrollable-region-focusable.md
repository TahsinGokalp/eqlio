---
title: Machen Sie scrollbare Bereiche per Tastatur erreichbar
criteria: 2.1.1, 2.1.3
---

## Was das bedeutet

Ein Element auf der Seite hat eine eigene Bildlaufleiste, weil sein Inhalt größer ist als der Kasten und sein `overflow` auf `auto` oder `scroll` gesetzt ist. Aber weder das Element noch etwas darin kann den Tastaturfokus erhalten.

Maus- und Touch-Nutzer können den Bereich scrollen, Tastaturnutzer können den Fokus aber nicht hineinbewegen; die Pfeiltasten und Bild-ab scrollen dann stattdessen die ganze Seite. Abgeschnittener Inhalt lässt sich so nie lesen. Manche Browser machen solche Bereiche inzwischen von selbst fokussierbar, aber nicht alle; die Seite sollte sich also nicht darauf verlassen.

## Wen es betrifft

- Tastaturnutzer, die den Bereich nicht scrollen können, um den verborgenen Inhalt zu sehen.
- Menschen mit motorischen Einschränkungen, die Schaltersteuerungen oder andere tastaturähnliche Eingaben verwenden.
- Screenreader-Nutzer, die unter Umständen nicht wissen, dass der Bereich scrollt oder was er enthält.

## So beheben Sie das

1. Fügen Sie dem scrollenden Element `tabindex="0"` hinzu, damit Tastaturnutzer es fokussieren und mit den Pfeiltasten scrollen können.
2. Geben Sie ihm einen Namen und eine Rolle, damit Screenreader ansagen, was es ist, zum Beispiel `role="region"` mit `aria-label` oder mit `aria-labelledby`, das auf seine Überschrift verweist.
3. Stellen Sie sicher, dass der Fokusindikator am Element deutlich sichtbar ist.
4. Enthält der Bereich Links oder Formularfelder, prüfen Sie, ob das Fokussieren dieser Elemente auch den verborgenen Teil in den sichtbaren Bereich scrollt; lässt sich so der gesamte Inhalt erreichen, ist kein zusätzlicher Tab-Stopp nötig.
5. Fragen Sie sich, ob das innere Scrollen überhaupt nötig ist. Den Inhalt mit der Seite mitwachsen zu lassen, ist oft für alle einfacher.

Die Prüfung findet scrollende Bereiche ohne fokussierbares Element. Ob jeder Teil des Inhalts erreichbar ist, erkennt sie nicht; testen Sie das mit der Tastatur.

## Beispiele

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Allgemeine Geschäftsbedingungen …</p>
  <p>Weiterer Text, der nicht hineinpasst …</p>
</div>
```

```html correct
<h2 id="terms-heading">Allgemeine Geschäftsbedingungen</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Allgemeine Geschäftsbedingungen …</p>
  <p>Weiterer Text, der nicht hineinpasst …</p>
</div>
```
