---
title: Geben Sie eingebetteten Objekten eine Textalternative
criteria: 1.1.1
---

## Was das bedeutet

Ein `<object>`-Element hat keine Textalternative. Es hat kein `aria-label`, `aria-labelledby` oder `title` und keinen lesbaren Ersatzinhalt zwischen seinen Tags. Ein Screenreader kann nur sagen, dass etwas eingebettet ist, nicht was.

Mit `<object>` werden zum Beispiel PDFs, Bilder, SVG-Dateien oder ältere Plug-in-Inhalte eingebettet. Was immer es zeigt: Menschen, die es nicht sehen können oder deren Browser es nicht darstellen kann, müssen erfahren, was es enthält und wie sie es auf anderem Weg erreichen.

## Wen es betrifft

- Blinde und sehbehinderte Menschen, die einen Screenreader oder eine Braillezeile verwenden.
- Menschen, deren Browser oder Gerät den eingebetteten Inhalt nicht darstellen kann.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, um den Inhalt anzusprechen.

## So beheben Sie das

1. Geben Sie dem `<object>` mit `aria-label` einen kurzen Namen, oder verweisen Sie mit `aria-labelledby` auf eine sichtbare Überschrift oder Bildunterschrift.
2. Setzen Sie Ersatzinhalt zwischen das öffnende und das schließende Tag, etwa einen Satz, der den Inhalt beschreibt, und einen Link zum Herunterladen. Browser zeigen ihn an, wenn sie das Objekt nicht darstellen können.
3. Verlinken Sie ein eingebettetes Dokument zusätzlich direkt, damit Menschen es in einem Programm öffnen können, das zu ihnen passt.
4. Ist das Objekt rein dekorativ, geben Sie ihm `role="presentation"` oder `role="none"`, damit es ignoriert wird; das ist selten.
5. Verwenden Sie wo möglich ein passenderes Element: `<img>` mit `alt` für Bilder, `<video>` für Videos.

Die Prüfung erkennt, ob ein Name oder Ersatztext vorhanden ist. Ob er den Inhalt wirklich beschreibt, muss ein Mensch beurteilen.

## Beispiele

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Jahresbericht 2025">
  <p>Ihr Browser kann dieses PDF nicht anzeigen.
    <a href="/reports/annual-2025.pdf">Jahresbericht 2025 herunterladen (PDF, 2 MB)</a>.</p>
</object>
```
