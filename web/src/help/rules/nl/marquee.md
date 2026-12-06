---
title: Vervang scrollende marquee-tekst door statische content
criteria: 2.2.2
---

## Wat het betekent

De pagina gebruikt een `<marquee>`-element. Dat laat tekst of afbeeldingen vanzelf over het scherm schuiven, en biedt de gebruiker geen ingebouwde manier om de beweging te pauzeren, te stoppen of te verbergen. Het element is verouderd in HTML en browsers gaan er niet op dezelfde manier mee om.

Bewegende content is moeilijk te lezen en moeilijk te negeren. Tekst die blijft schuiven, kan door trage lezers helemaal worden gemist, en de beweging trekt de aandacht weg van de rest van de pagina. Content die langer dan vijf seconden naast andere content beweegt, heeft een manier nodig waarmee de gebruiker haar kan pauzeren, stoppen of verbergen, en `<marquee>` heeft die niet.

De controle vindt het element zelf. Ze herkent geen andere soorten bewegende content, zoals CSS-animaties of tickers met scripts, die een persoon aan dezelfde eis moet toetsen.

## Wie het treft

- Mensen met een aandachts- of cognitieve beperking, die zich moeilijk op de rest van de pagina kunnen richten terwijl er iets blijft bewegen.
- Slechtziende mensen of mensen met leesproblemen, zoals dyslexie, die bewegende tekst niet snel genoeg kunnen lezen.
- Gebruikers van een schermvergroter, die maar een deel van het scherm zien en bewegende tekst kwijtraken als die uit beeld schuift.
- Mensen met een evenwichtsstoornis, bij wie beweging klachten kan geven.

## Hoe je het oplost

1. Verwijder het `<marquee>`-element en toon de inhoud als gewone, statische tekst.
2. Is de content een reeks nieuwsberichten of mededelingen, toon die dan als korte lijst, of toon één item tegelijk en laat mensen met knoppen tussen items wisselen.
3. Moet de beweging blijven, bouw die dan met CSS of een script en bied een zichtbaar bedieningselement om te pauzeren of te stoppen dat met het toetsenbord werkt.
4. Respecteer de media query `prefers-reduced-motion` door de animatie uit te zetten voor mensen die om minder beweging vragen.
5. Zorg dat het hele bericht beschikbaar is zonder te wachten tot het voorbij is geschoven.

## Voorbeelden

```html incorrect
<marquee>Onze kantoren zijn maandag gesloten wegens onderhoud.</marquee>
```

```html correct
<p class="notice">Onze kantoren zijn maandag gesloten wegens onderhoud.</p>
```
