---
title: Stop animaties wanneer mensen om minder beweging vragen
criteria: 2.2.2, 2.3.3
---

## Wat het betekent

Veel mensen zetten in hun besturingssysteem of browser een instelling voor minder beweging aan, omdat bewegende content hen afleidt of misselijk maakt. Pagina's kunnen deze instelling lezen met de media feature `prefers-reduced-motion`. Content die vanzelf langer dan vijf seconden beweegt, moet te pauzeren, te stoppen of te verbergen zijn, en beweging die door een interactie begint, moet uit te zetten zijn.

Deze controle draait alleen wanneer het project de modus voor minder beweging aanzet. Tijdens de scan laadt een echte browser de pagina en zet daarna `prefers-reduced-motion: reduce` aan zonder de pagina opnieuw te laden. De controle meldt CSS-animaties en Web Animations die nog eindeloos of nog langer dan vijf seconden doorlopen. Ze bekijkt de pagina ook ongeveer 1,5 seconde en meldt elementen die nog bewegen binnen een bovenliggend element dat stilstaat, of die in- en uitfaden, zoals een ticker of een carrousel die door een script wordt bewogen.

Elk resultaat blijft ter beoordeling en wordt nooit als fout gemeld. Een knop om te pauzeren of te stoppen voldoet ook aan succescriterium 2.2.2 wanneer de pagina de instelling negeert, en 2.3.3 is een succescriterium van niveau AAA. Omdat de instelling wordt aangezet nadat de pagina is geladen, wordt een script dat haar alleen bij het laden leest, gezien als een script dat haar negeert. Video wordt door de mediacontroles gecontroleerd, niet door deze regel.

## Wie het treft

- Mensen met een evenwichtsstoornis, die duizelig of misselijk kunnen worden wanneer content beweegt, zoomt of schuift.
- Mensen met aandachts- of leesproblemen, die zich niet op de tekst kunnen concentreren terwijl er iets naast beweegt.
- Mensen met migraine, bij wie beweging een aanval kan uitlokken.

## Hoe je het oplost

1. Zet animaties die niet essentieel zijn binnen `@media (prefers-reduced-motion: no-preference)`, of zet ze uit binnen `@media (prefers-reduced-motion: reduce)`.
2. Controleer in scripts `matchMedia('(prefers-reduced-motion: reduce)')` voordat je beweging start, en luister naar het `change`-event, zodat beweging ook stopt wanneer de instelling later verandert.
3. Geef carrousels, tickers en andere content die langer dan vijf seconden beweegt een zichtbare knop om te pauzeren of te stoppen.
4. Zet de instelling voor minder beweging zelf aan en controleer of niets op de pagina blijft bewegen.

## Voorbeelden

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
