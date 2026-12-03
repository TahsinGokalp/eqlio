---
title: Geben Sie jeder Schaltfläche einen zugänglichen Namen
criteria: 4.1.2
---

## Was das bedeutet

Ein `<button>`-Element oder ein Element mit `role="button"` hat keinen zugänglichen Namen. Assistierende Technik sagt es nur als „Schaltfläche“ an, sodass die Nutzenden vor dem Drücken nicht erkennen können, was es tut.

Das kommt häufig bei Symbolschaltflächen vor: ein mit SVG gezeichnetes „X“ zum Schließen, ein Hamburger-Menüsymbol oder eine Schaltfläche, deren einziger Inhalt ein Bild ohne `alt`-Text ist. Es passiert auch, wenn eine Beschriftung zwar vorhanden ist, aber mit `aria-hidden="true"` oder `display: none` verborgen wird.

Die automatische Prüfung findet Schaltflächen ganz ohne Namen. Ob ein Name aussagekräftig ist, kann sie nicht beurteilen: „Klicken“, „Schaltfläche“ oder „Symbol“ bestehen die Prüfung, sagen den Nutzenden aber nichts. Lesen Sie die Namen selbst.

## Wen es betrifft

- Screenreader-Nutzende, die „Schaltfläche“ hören, ohne Hinweis auf die Aktion.
- Menschen, die Sprachsteuerung verwenden und einen Namen brauchen, den sie aussprechen können, um die Schaltfläche zu drücken.
- Menschen, die sich mit der Liste der Bedienelemente des Browsers auf einer Seite bewegen; dort sehen unbenannte Schaltflächen alle gleich aus.

## So beheben Sie das

1. Setzen Sie wann immer möglich sichtbaren Text in die Schaltfläche. Das hilft allen, nicht nur Nutzenden assistierender Technik.
2. Fügen Sie einer Schaltfläche, die nur aus einem Symbol besteht, ein `aria-label` mit der Aktion hinzu („Schließen“, „Menü öffnen“) oder setzen Sie visuell verborgenen Text hinein, und setzen Sie `aria-hidden="true"` auf das dekorative Symbol.
3. Enthält die Schaltfläche ein `<img>`, geben Sie dem Bild ein `alt`, das die Aktion beschreibt.
4. Setzen Sie bei `<input type="button">` oder `<input type="submit">` das `value`-Attribut.
5. Benennen Sie die Aktion, nicht das Symbol: „Suchen“, nicht „Lupe“.
6. Wo mehrere Schaltflächen Ähnliches tun, machen Sie jeden Namen unterscheidbar, zum Beispiel „Blaue Tasse entfernen“ statt fünf Schaltflächen namens „Entfernen“.

## Beispiele

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Schließen"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Suchen"></button>
```
