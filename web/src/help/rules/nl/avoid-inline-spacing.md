---
title: Laat gebruikers tekstafstand uit inline stijlen overschrijven
criteria: 1.4.12
---

## Wat het betekent

Een element stelt `line-height`, `letter-spacing` of `word-spacing` in via zijn `style`-attribuut en markeert die met `!important`. Inline stijlen met `!important` winnen van bijna elk gebruikersstylesheet, elke browserextensie en elk leeshulpmiddel, dus mensen die meer ruimte nodig hebben om prettig te lezen, kunnen die op deze tekst niet aanpassen.

WCAG verwacht dat mensen de regelhoogte kunnen vergroten tot 1,5 keer de lettergrootte, de alinea-afstand tot 2 keer, de letterafstand tot 0,12 keer en de woordafstand tot 0,16 keer, zonder dat content of functionaliteit verloren gaat. Dat kan alleen als de pagina de waarden niet vastzet.

De automatische controle kijkt alleen naar inline `style`-attributen. Ze ziet geen `!important`-regels in je stylesheets, en test niet of tekst overlapt of wordt afgesneden als de afstand groter wordt. Probeer een bookmarklet voor tekstafstand of een gebruikersstylesheet om de hele pagina te controleren.

## Wie het treft

- Mensen met dyslexie, die vaak makkelijker lezen met extra ruimte tussen letters, woorden en regels.
- Slechtziende mensen, die grotere afstanden misschien combineren met zoomen.
- Mensen met een cognitieve beperking, die baat hebben bij minder volle tekst.

## Hoe je het oplost

1. Verwijder `!important` uit inline declaraties van `line-height`, `letter-spacing` en `word-spacing`.
2. Nog beter: verplaats de afstanden naar je stylesheet, waar ze makkelijker te beheren en te overschrijven zijn.
3. Vermijd vaste hoogtes op containers met tekst, zodat regels kunnen teruglopen en het vak kan meegroeien als de afstand toeneemt.
4. Vermijd `overflow: hidden` op tekstvakken, tenzij je zeker weet dat de content ook met grotere afstanden nog past.
5. Test met de bovenstaande afstanden toegepast en controleer dat er geen tekst wordt afgesneden, overlapt of verborgen.

## Voorbeelden

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  Bezorging duurt drie tot vijf werkdagen.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  Bezorging duurt drie tot vijf werkdagen.
</p>
```
