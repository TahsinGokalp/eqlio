---
title: Laat zien waar de toetsenbordfocus is
criteria: 2.4.7
---

## Wat het betekent

Wanneer iemand op Tab drukt, moet het element dat de focus krijgt zichtbaar veranderen, zodat die persoon ziet waar hij of zij op de pagina is. Tijdens de scan drukt een echte browser met Tab door de pagina. Bij elke stop vergelijkt hij het element en het gebied eromheen (8 pixels aan elke kant) met en zonder focus.

De controle meldt een fout wanneer er op het scherm helemaal niets verandert, meestal omdat de pagina de outline van de browser weghaalt met `outline: none` en er niets voor in de plaats zet. Ze meldt een element ter beoordeling wanneer de verandering heel klein is, of wanneer de focus terechtkomt op een element dat buiten het scherm staat of geen afmeting heeft, zoals de links van een gesloten menu dat alleen uit beeld is geschoven.

De controle kan zien dat er iets veranderde, niet of die verandering goed opvalt. Een dunne, lichte lijn kan de controle doorstaan en toch moeilijk te zien zijn. Bekijk de gemelde elementen zelf, en druk met Tab door de pagina om te zien waar de focus heen gaat.

## Wie het treft

- Toetsenbordgebruikers, die niet kunnen zien welke link of knop ze gaan activeren.
- Slechtziende mensen of mensen met aandachtsproblemen, die een duidelijke, sterke focusindicator nodig hebben om bij te houden waar ze zijn.
- Mensen die een schakelaar of spraakbesturing samen met het toetsenbord gebruiken.

## Hoe je het oplost

1. Geef elk focusbaar element een zichtbare focusstijl, bijvoorbeeld met `:focus-visible`.
2. Gebruik een outline met wat afstand tot het element, in een kleur met genoeg contrast tegen zowel het element als de achtergrond.
3. Zet nooit `outline: none` of `outline: 0` zonder een vervanging die minstens zo goed te zien is.
4. Verberg de links van gesloten menu's en panelen met `display: none`, `visibility: hidden` of het attribuut `inert`, zodat de focus niet terechtkomt op iets wat niet te zien is.
5. Druk met Tab door de pagina en controleer of je altijd kunt zien waar de focus is.

## Voorbeelden

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Producten</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Producten</a>
  <a href="/contact">Contact</a>
</nav>
```
