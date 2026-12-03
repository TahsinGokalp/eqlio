---
title: Geben Sie Bild-Schaltflächen einen Alternativtext, der ihre Aktion nennt
criteria: 1.1.1, 4.1.2
---

## Was das bedeutet

Ein `<input type="image">` hat keine Textalternative. Diese Art von Input ist eine Absende-Schaltfläche, die als Bild dargestellt wird; das Bild ist also ihre einzige Beschriftung. Ohne `alt`-Attribut (oder `aria-label` bzw. `aria-labelledby`) kann assistierende Technik nur „Schaltfläche“ ansagen oder liest den Dateinamen des Bildes vor.

Da das Bild als Schaltfläche dient, sollte sein Alternativtext die Aktion beschreiben, nicht das Bild. Ein Lupensymbol sollte als „Suchen“ angesagt werden, nicht als „Lupe“.

Die Prüfung findet fehlende oder leere Alternativtexte. Ob der Text zu dem passt, was die Schaltfläche tatsächlich tut, kann sie nicht beurteilen; das sollte ein Mensch prüfen.

## Wen es betrifft

- Blinde und sehbehinderte Menschen, die einen Screenreader oder eine Braillezeile verwenden.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, den sie sagen können, um die Schaltfläche zu betätigen.
- Menschen, die mit abgeschalteten Bildern surfen oder bei denen Bilder nicht laden und die sonst ein leeres Bedienelement sehen.
- Menschen mit kognitiven Beeinträchtigungen, denen ein klares Wort für die Aktion hilft.

## So beheben Sie das

1. Fügen Sie jedem `<input type="image">` ein `alt`-Attribut hinzu.
2. Nennen Sie die Aktion, die die Schaltfläche ausführt: „Suchen“, „Anmelden“, „Zur Kasse“.
3. Enthält das Bild Text, nehmen Sie diesen Text in `alt` auf.
4. Verwenden Sie nicht `alt=""`. Anders als ein dekoratives Bild braucht eine Bild-Schaltfläche immer einen Namen, weil sie ein Bedienelement ist.
5. Erwägen Sie ein `<button type="submit">` mit einem `<img>` oder Inline-SVG darin; es lässt sich leichter gestalten und beschriften.

## Beispiele

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Suchbegriffe">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Suchbegriffe">
  <input type="image" src="/icons/magnifier.svg" alt="Suchen">
</form>
```
