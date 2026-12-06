---
title: Houd randen van bedieningselementen en pictogrammen zichtbaar bij geforceerde kleuren
criteria: 1.4.11
---

## Wat het betekent

Bij geforceerde kleuren, zoals een contrastthema in Windows, vervangt de browser de kleuren van de pagina door een klein aantal kleuren dat de persoon zelf heeft gekozen. Achtergrondkleuren krijgen de achtergrondkleur van het thema, en kleurverlopen op de achtergrond en schaduwen (`box-shadow`) worden verwijderd. Een knop of veld waarvan de vorm alleen daarmee zichtbaar was, verliest zijn rand, en mensen zien niet meer waar het staat. Een pictogram dat als gekleurde vorm is getekend, kan veranderen in een egaal blok van één kleur, of verdwijnen.

Deze controle draait alleen als het project de modus voor geforceerde kleuren inschakelt. Tijdens de scan zet een echte browser `forced-colors: active` aan. De controle meldt bedieningselementen, zoals knoppen, formuliervelden en elementen met `role="button"`, die geen rand hebben en waarvan de vorm alleen werd getoond door een achtergrondkleur, een kleurverloop of een schaduw. Ze meldt ook kleine afbeeldingen zonder tekst, zoals SVG-, CSS-mask- en achtergrondpictogrammen tot 96 pixels, die één egale kleur worden. Een typisch geval is een pictogram dat is getekend met `mask-image` en `background-color`.

Elk resultaat blijft over voor beoordeling: de controle ziet dat de rand of de afbeelding is veranderd, niet of mensen het bedieningselement nog kunnen gebruiken. In dezelfde modus vergelijkt de scanner ook elk focusbaar element met en zonder focus, en meldt hij focus die niet meer te zien is onder de toetsenbordregel `keyboard-focus-visible`, eveneens voor beoordeling.

## Wie het treft

- Slechtziende mensen die een contrastthema gebruiken om het scherm te lezen.
- Mensen met lichtgevoeligheid of migraine die donkere geforceerde kleuren gebruiken.
- Mensen met leesproblemen die hun eigen kleuren kiezen om vermoeidheid te verminderen.

## Hoe je het oplost

1. Geef knoppen en velden een transparante rand, zoals `border: 1px solid transparent`. Geforceerde kleuren maken die zichtbaar.
2. Teken SVG-pictogrammen met `currentColor`, zodat ze de tekstkleur krijgen die de persoon heeft gekozen.
3. Zet bij pictogrammen die met een CSS-mask zijn getekend `background-color: CanvasText` of `ButtonText` binnen `@media (forced-colors: active)`, of gebruik `forced-color-adjust` met zorg.
4. Vertrouw voor de focus of de rand van een bedieningselement niet op `box-shadow`; gebruik `outline`, dat geforceerde kleuren behouden.
5. Zet zelf een contrastthema aan en controleer of elk bedieningselement en elk pictogram nog te zien is.

## Voorbeelden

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
