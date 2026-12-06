---
title: Combineer labels voor braille met een gewoon tekstequivalent
criteria: 4.1.2
---

## Wat het betekent

Een element gebruikt `aria-braillelabel` of `aria-brailleroledescription` zonder het gewone attribuut waar het naast hoort te staan. Met deze braille-attributen kunnen auteurs een kortere of speciaal opgemaakte versie van een naam of rolbeschrijving geven voor brailleleesregels. Ze zijn bedoeld als aanvulling, nooit als enige bron van die informatie.

De paren zijn:

- `aria-braillelabel` heeft alleen zin op een element dat al een toegankelijke naam heeft, uit de inhoud, een `<label>`, `aria-label` of `aria-labelledby`.
- `aria-brailleroledescription` heeft alleen zin samen met een `aria-roledescription`.

Als de gewone versie ontbreekt, hebben spraakuitvoer en de meeste andere hulpmiddelen niets om aan te kondigen, en brailleleesregels die de nieuwere attributen niet ondersteunen evenmin. Slechts een kleine groep gebruikers krijgt de tekst, en voor alle anderen heeft het bedieningselement geen naam.

## Wie het treft

- Gebruikers van een schermlezer die met spraak luisteren, die geen naam of geen eigen rolbeschrijving krijgen.
- Braillegebruikers van wie de brailleleesregel of schermlezer de braille-attributen nog niet ondersteunt.
- Gebruikers van spraakbesturing, die een naam nodig hebben om hardop te zeggen.

## Hoe je het oplost

1. Zorg bij elke `aria-braillelabel` eerst dat het element een echte toegankelijke naam heeft. Voeg zichtbare tekst, een `<label>`, `aria-label` of `aria-labelledby` toe.
2. Voeg bij elke `aria-brailleroledescription` een `aria-roledescription` met de volledige formulering toe.
3. Vraag je af of je het braille-attribuut wel nodig hebt. Meestal werkt de gewone naam prima in braille, en is de brailleversie alleen nodig voor echte afkortingen of symbolen die braillegebruikers verwachten.
4. Houd de brailleversie inhoudelijk gelijk aan de gewone; het hoort een kortere vorm te zijn, geen andere informatie.
5. De controle bevestigt dat er een gewoon equivalent is. Ze kan niet beoordelen of de brailletekst een zinnige afkorting is, dus laat die zo mogelijk nakijken door iemand die braille leest.

## Voorbeelden

```html incorrect
<button type="button" aria-braillelabel="vrz">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="dia">Kwartaalcijfers</article>
```

```html correct
<button type="button" aria-label="Verzenden" aria-braillelabel="vrz">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="dia" aria-brailleroledescription="dia">Kwartaalcijfers</article>
```
