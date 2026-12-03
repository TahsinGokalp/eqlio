---
title: Geben Sie SVG-Bildern eine Textalternative
criteria: 1.1.1
---

## Was das bedeutet

Ein `<svg>`-Element hat `role="img"` (oder eine ähnliche Bildrolle), aber keine Textalternative. Es hat kein `<title>`-Kindelement, kein `aria-label` und kein `aria-labelledby`. Die Rolle weist assistierende Technik an, die Zeichnung als ein einziges Bild zu behandeln; ein Screenreader sagt daher „Bild“ an, ohne zu sagen, was es zeigt.

Inline-SVG wird für Logos, Symbole, Diagramme und Illustrationen verwendet. Hat die Zeichnung eine Bedeutung, muss diese Bedeutung auch als Text verfügbar sein.

## Wen es betrifft

- Blinde und sehbehinderte Menschen, die einen Screenreader oder eine Braillezeile verwenden.
- Nutzer der Sprachsteuerung, wenn das SVG der einzige Inhalt eines Links oder einer Schaltfläche ist.
- Menschen, die Werkzeuge nutzen, die Seiteninhalte vorlesen.

## So beheben Sie das

1. Fügen Sie als erstes Kindelement des `<svg>` ein `<title>` mit einer kurzen Beschreibung hinzu, oder fügen Sie dem `<svg>` ein `aria-label` hinzu.
2. Beschreibt bereits eine sichtbare Bildunterschrift die Grafik, verweisen Sie mit `aria-labelledby` auf die `id` der Bildunterschrift.
3. Halten Sie bei einem Diagramm den Namen kurz und geben Sie die vollständigen Angaben im Text daneben oder in einer Tabelle.
4. Ist das SVG dekorativ oder wiederholt es sichtbaren Text daneben, entfernen Sie `role="img"` und fügen Sie stattdessen `aria-hidden="true"` hinzu.
5. In einem Link oder einer Schaltfläche sollte der Name die Aktion beschreiben, etwa „Suchen“, nicht die Form, etwa „Lupe“.

Die Prüfung erkennt, dass ein Name vorhanden ist. Ob der Name zum Bild passt, erkennt sie nicht; das muss ein Mensch beurteilen.

## Beispiele

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Warnung</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
