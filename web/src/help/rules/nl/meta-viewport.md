---
title: Laat mensen op de pagina inzoomen
criteria: 1.4.4
---

## Wat het betekent

Het `<meta name="viewport">`-element van de pagina belet mensen om in te zoomen. Het zet `user-scalable=no` (of `0`), of zet `maximum-scale` zo laag dat de pagina niet tot twee keer haar grootte kan worden vergroot.

Op telefoons en tablets is knijpend zoomen vaak de enige manier om kleine tekst leesbaar te maken. Zet een pagina dat uit, dan kunnen mensen die grotere tekst nodig hebben die op geen enkele manier krijgen. Sommige mobiele browsers negeren deze instellingen inmiddels, maar veel apps en ingebouwde browsers volgen ze nog, dus de pagina mag daar niet op rekenen.

## Wie het treft

- Slechtziende mensen die tekst vergroten om te lezen.
- Oudere mensen en iedereen die bij slecht licht op een klein scherm leest.
- Mensen met een lees- of cognitieve beperking die grotere tekst makkelijker kunnen volgen.
- Mensen die inzoomen om kleine details in afbeeldingen, kaarten of grafieken te zien.

## Hoe je het oplost

1. Verwijder `user-scalable=no` of `user-scalable=0` uit het `content`-attribuut.
2. Verwijder `maximum-scale`, of zet het op minstens `2` (een waarde van `5` of meer is beter, zodat mensen veel verder dan twee keer kunnen inzoomen).
3. Houd `width=device-width, initial-scale=1`, wat de meeste responsieve pagina's nodig hebben.
4. Controleer of de lay-out ingezoomd nog werkt: tekst moet opnieuw schikken en niet worden afgesneden of overlappen.
5. Was zoomen uitgezet om te voorkomen dat een lay-out verspringt, bijvoorbeeld wanneer een formulierveld de focus krijgt, los dan de oorzaak op, bijvoorbeeld door formuliervelden een lettergrootte van minstens 16px te geven.

De controle leest alleen de viewport-instellingen. Ze kan niet zien of de pagina bij 200% zoom nog goed werkt, dus test dat zelf.

## Voorbeelden

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
