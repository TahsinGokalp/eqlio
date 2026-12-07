---
title: Geef elk frame een naam die de content beschrijft
criteria: 4.1.2
---

## Wat het betekent

Een `<iframe>` of `<frame>` heeft geen toegankelijke naam. Het heeft geen `title`-attribuut of de `title` is leeg, en er is ook geen `aria-label` of `aria-labelledby`. Als een schermlezer bij het frame komt, kan hij alleen "frame" aankondigen of het adres van de ingesloten pagina voorlezen, wat zelden helpt.

Frames bevatten vaak belangrijke content: video's, kaarten, betaalformulieren, chatvensters, advertenties. Een naam laat mensen beslissen of ze het frame in gaan of het overslaan, en helpt ze het terug te vinden in een lijst met de frames van de pagina.

De controle ziet of er een naam is. Ze kan niet beoordelen of de naam betekenisvol is; een `title` als "iframe" of "frame1" komt door de controle maar helpt niemand, dus een mens moet de namen lezen.

## Wie het treft

- Gebruikers van een schermlezer, die de naam van het frame horen als ze erbij komen of als ze de frames op een pagina opsommen.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken als ze naar het frame willen gaan.
- Mensen die een brailleleesregel gebruiken, waarop een frame zonder naam als kale rol verschijnt.

## Hoe je het oplost

1. Voeg een `title`-attribuut toe aan elke `<iframe>` en `<frame>`.
2. Beschrijf in een paar woorden wat het frame bevat of doet: "Kaart met de locatie van de winkel", "Betaalformulier voor kaartbetaling", "Demovideo van het product".
3. Vermijd algemene woorden zoals "iframe", "embed" of "content" op zichzelf.
4. Als het frame decoratief of puur technisch is (bijvoorbeeld een verborgen trackingframe), verberg het dan voor iedereen met `hidden` of `display: none` en geef het geen focusbare content, in plaats van het zonder naam te laten.
5. Als een zichtbare kop de ingesloten content al beschrijft, kun je er met `aria-labelledby` naar verwijzen in plaats van de tekst in `title` te herhalen.
6. Maak de naam uniek als er meerdere frames op de pagina staan.

## Voorbeelden

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Kaart met onze winkel aan de Havenstraat"></iframe>
```
