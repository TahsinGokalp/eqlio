---
title: Geben Sie eigenen Schaltflächen, Links und Menüpunkten einen Namen
criteria: 4.1.2
---

## Was das bedeutet

Ein Element mit `role="button"`, `role="link"` oder `role="menuitem"` hat keinen zugänglichen Namen. Das sind selbst gebaute Bedienelemente aus Elementen wie `<div>` oder `<span>`. Weil sie keine nativen Schaltflächen oder Links sind, erhalten sie ihren Namen nur aus ihrem Textinhalt, aus `aria-label`, `aria-labelledby` oder `title`, und hier liefert keine dieser Quellen etwas Brauchbares.

Eine häufige Ursache ist ein Bedienelement, das nur aus einem Symbol besteht: Der sichtbare Inhalt ist ein SVG oder ein Zeichen aus einer Symbolschrift, also gibt es keinen Text, den assistierende Technik vorlesen kann. Ein Screenreader sagt dann nur „Schaltfläche“ oder „Link“, und die Nutzenden müssen raten, was das Element tut.

Die Prüfung findet Bedienelemente ohne Namen. Ob ein gefundener Name klar und zutreffend ist, kann sie nicht beurteilen; das muss weiterhin ein Mensch prüfen.

## Wen es betrifft

- Screenreader-Nutzende, die die Rolle hören, aber keinen Hinweis darauf, was das Bedienelement tut.
- Menschen, die Sprachsteuerung verwenden und ein Bedienelement, das sie nicht benennen können, nicht aktivieren können.
- Menschen, die sich mit der Liste der Links und Schaltflächen des Browsers oder der assistierenden Technik auf einer Seite bewegen.

## So beheben Sie das

1. Ersetzen Sie das selbst gebaute Bedienelement nach Möglichkeit durch ein natives `<button>` oder `<a href>`. Diese bringen Tastaturbedienung und die richtige Rolle von sich aus mit, brauchen aber trotzdem einen Namen.
2. Hat das Bedienelement sichtbaren Text, stellen Sie sicher, dass es echter Text im Element ist und nicht vor assistierender Technik verborgen wird.
3. Fügen Sie einem Bedienelement, das nur aus einem Symbol besteht, ein `aria-label` hinzu, das sagt, was es tut („Schließen“, „Nächste Seite“), oder fügen Sie darin visuell verborgenen Text ein.
4. Gibt es an anderer Stelle bereits eine sichtbare Beschriftung, verweisen Sie mit `aria-labelledby` darauf.
5. Kennzeichnen Sie das dekorative Symbol selbst mit `aria-hidden="true"`, damit es keine überflüssigen Ansagen erzeugt.
6. Verwenden Sie die Aktion oder das Ziel als Namen, nicht eine Beschreibung des Symbols: „Suchen“, nicht „Lupe“.

## Beispiele

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Schließen">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Hilfe</span>
```
