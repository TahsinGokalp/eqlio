---
title: Speel geen geluid automatisch af zonder manier om het te stoppen
criteria: 1.4.2
---

## Wat het betekent

Een `<video>`- of `<audio>`-element heeft het `autoplay`-attribuut en speelt bij het openen van de pagina langer dan drie seconden geluid af, en er is op het element geen bedieningselement om het te pauzeren of het geluid zachter te zetten.

Geluid dat vanzelf begint, concurreert met al het andere waar de gebruiker naar luistert. Voor gebruikers van een schermlezer kan het de spraak overstemmen die ze nodig hebben om juist het bedieningselement te vinden dat het geluid zou stoppen.

## Wie het treft

- Gebruikers van een schermlezer, bij wie de spraakuitvoer wordt overstemd door het geluid van de pagina.
- Mensen met een aandachts- of cognitieve beperking, die makkelijk worden afgeleid door onverwacht geluid.
- Mensen met een hoortoestel of met gevoeligheid voor geluid.
- Iedereen in een stille omgeving, op het werk of in een openbare ruimte.

## Hoe je het oplost

1. Verwijder `autoplay` en laat de gebruiker het afspelen starten.
2. Moet de media vanzelf starten, voeg dan het `muted`-attribuut toe, zodat ze zonder geluid speelt tot de gebruiker het geluid aanzet.
3. Voeg het `controls`-attribuut toe, of eigen duidelijk gelabelde knoppen voor pauzeren en volume, geplaatst vóór de media, zodat ze makkelijk te vinden zijn.
4. Is het geluid kort, houd het dan onder de drie seconden en herhaal het niet.
5. Zorg dat het bedieningselement alleen het geluid van de pagina stopt, niet het volume van het hele apparaat.

De controle kijkt naar de attributen van het element en, waar het kan, naar de lengte van de media. Ze kan de lengte niet altijd vooraf weten, en ook niet of een eigen bedieningselement elders op de pagina het geluid stopt, dus ze vraagt je misschien om dat met de hand te bevestigen.

## Voorbeelden

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
