---
title: Verwenden Sie nur echte ARIA-Attributnamen
criteria: 4.1.2
---

## Was das bedeutet

Ein Element hat ein Attribut, das mit `aria-` beginnt, aber in der ARIA-Spezifikation nicht definiert ist. Browser geben nur die Attribute weiter, die sie kennen; ein falsch geschriebenes oder erfundenes Attribut wird also stillschweigend ignoriert. Der Zustand oder die Beziehung, die es beschreiben sollte, erreicht assistierende Technik nie.

Meist handelt es sich um Tippfehler (`aria-lable`, `aria-labeledby` mit nur einem „l“), um erfundene Namen, die von Projekt zu Projekt kopiert wurden, oder um Attribute aus einem alten Entwurf der Spezifikation. Manchmal verwendet auch eine Komponentenbibliothek das Präfix `aria-` für eigene Einstellungen, mit derselben Wirkung.

Die automatische Prüfung vergleicht jeden `aria-`-Attributnamen mit der Liste in der Spezifikation. Was Sie schreiben wollten, kann sie nicht erkennen; Sie müssen also entscheiden, welches echte Attribut es ersetzen soll, falls überhaupt eines.

## Wen es betrifft

- Screenreader-Nutzende, denen der Name, der Zustand oder die Beschreibung entgeht, die das Attribut liefern sollte.
- Menschen, die Sprachsteuerung verwenden, wenn das fehlerhafte Attribut einem Bedienelement seinen Namen geben sollte.
- Entwicklerinnen und Entwickler, die die Seite pflegen und womöglich glauben, das Element sei barrierefrei, weil ein ARIA-Attribut vorhanden ist.

## So beheben Sie das

1. Sehen Sie sich jedes gemeldete Attribut an und ermitteln Sie den richtigen Namen. Häufige Korrekturen sind `aria-label`, `aria-labelledby` (mit zwei „l“), `aria-describedby` und `aria-expanded`.
2. Ist das Attribut gar nicht für assistierende Technik gedacht, benennen Sie es in ein `data-`-Attribut um, zum Beispiel `data-tooltip-position`.
3. Passt kein echtes Attribut zu Ihrem Bedarf, suchen Sie nach einem nativen HTML-Element oder einer anderen ARIA-Rolle, statt ein Attribut zu erfinden.
4. Prüfen Sie nach dem Umbenennen, ob der Wert für das korrigierte Attribut gültig ist und ob das Attribut für die Rolle des Elements erlaubt ist.
5. Achten Sie auf das Problem in Vorlagen und gemeinsam genutzten Komponenten, wo sich ein einziger Tippfehler über viele Seiten wiederholen kann.

## Beispiele

```html incorrect
<input type="search" aria-lable="Produkte suchen">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Dialog schließen</span>
```

```html correct
<input type="search" aria-label="Produkte suchen">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Dialog schließen</span>
```
