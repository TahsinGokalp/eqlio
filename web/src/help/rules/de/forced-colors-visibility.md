---
title: Ränder von Bedienelementen und Symbole mit erzwungenen Farben sichtbar halten
criteria: 1.4.11
---

## Was das bedeutet

Mit erzwungenen Farben, etwa einem Kontrastdesign in Windows, ersetzt der Browser die Farben der Seite durch eine kleine Auswahl, die die Person festgelegt hat. Hintergrundfarben nehmen die Hintergrundfarbe des Designs an, Farbverläufe im Hintergrund und Schatten (`box-shadow`) werden entfernt. Eine Schaltfläche oder ein Formularfeld, dessen Form nur dadurch zu sehen war, verliert seinen Rand, und man sieht nicht mehr, wo es ist. Ein Symbol, das als farbige Form gezeichnet ist, kann zu einer einfarbigen Fläche werden oder verschwinden.

Diese Prüfung läuft nur, wenn im Projekt der Modus „Erzwungene Farben“ eingeschaltet ist. Beim Scan schaltet ein echter Browser `forced-colors: active` ein. Die Prüfung meldet Bedienelemente wie Schaltflächen, Formularfelder und Elemente mit `role="button"`, die keinen Rahmen haben und deren Form nur durch eine Hintergrundfarbe, einen Farbverlauf oder einen Schatten zu sehen war. Außerdem meldet sie kleine Bilder ohne Text, etwa SVG-, CSS-Masken- und Hintergrundsymbole bis 96 Pixel, die zu einer einzigen Farbfläche werden. Ein typischer Fall ist ein Symbol, das mit `mask-image` und `background-color` gezeichnet ist.

Alle Ergebnisse bleiben zur Prüfung: Die Prüfung sieht, dass sich der Rand oder das Bild verändert hat, aber nicht, ob man das Bedienelement noch benutzen kann. Im selben Modus vergleicht der Scanner außerdem jedes fokussierbare Element mit und ohne Fokus und meldet einen Fokus, der nicht mehr zu sehen ist, unter der Tastaturregel `keyboard-focus-visible`, ebenfalls zur Prüfung.

## Wen es betrifft

- Menschen mit Sehbehinderung, die zum Lesen ein Kontrastdesign verwenden.
- Menschen mit Lichtempfindlichkeit oder Migräne, die dunkle erzwungene Farben verwenden.
- Menschen mit Leseschwierigkeiten, die ihre eigenen Farben wählen, um die Augen zu schonen.

## So beheben Sie das

1. Geben Sie Schaltflächen und Formularfeldern einen transparenten Rahmen, etwa `border: 1px solid transparent`. Erzwungene Farben machen ihn sichtbar.
2. Zeichnen Sie SVG-Symbole mit `currentColor`, damit sie die Textfarbe annehmen, die die Person gewählt hat.
3. Setzen Sie für Symbole, die mit einer CSS-Maske gezeichnet sind, in `@media (forced-colors: active)` die Eigenschaft `background-color: CanvasText` oder `ButtonText`, oder verwenden Sie `forced-color-adjust` mit Bedacht.
4. Verlassen Sie sich für den Fokus oder den Rand eines Bedienelements nicht auf `box-shadow`; verwenden Sie `outline`, das erzwungene Farben beibehalten.
5. Schalten Sie selbst ein Kontrastdesign ein und prüfen Sie, dass alle Bedienelemente und Symbole noch zu sehen sind.

## Beispiele

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
