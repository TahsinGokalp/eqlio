---
title: Gebruik geen ARIA-attributen die voor het element verboden zijn
criteria: 4.1.2
---

## Wat het betekent

Een element gebruikt een ARIA-attribuut dat voor zijn rol uitdrukkelijk verboden is. Het meest voorkomende geval is een naam, `aria-label` of `aria-labelledby`, op een element dat geen naam mag hebben. Daaronder vallen gewone `<div>`- en `<span>`-elementen zonder rol (hun rol is `generic`), elementen met `role="presentation"` of `role="none"`, en rollen op tekstniveau zoals `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` en `caption`.

Browsers en schermlezers gaan niet consequent met deze attributen om. Sommige negeren het label, zodat de tekst de gebruiker nooit bereikt; andere lezen het voor in plaats van de inhoud, zodat de zichtbare tekst verloren gaat. Hoe dan ook kan de auteur er niet op rekenen wat er te horen is.

De controle vindt het verboden attribuut. Ze kan niet weten wat de auteur ermee bedoelde, dus moet je zelf bepalen hoe je die informatie op de juiste manier overbrengt.

## Wie het treft

- Gebruikers van een schermlezer, die afhankelijk van hun software het label missen of de inhoud die het verving.
- Gebruikers van een brailleleesregel, die met dezelfde inconsistentie te maken hebben.
- Gebruikers van spraakbesturing, die niet op het label kunnen vertrouwen om het element aan te spreken.

## Hoe je het oplost

1. Vraag je af wat het label moest doen. Als het informatie toevoegt die ziende gebruikers uit een pictogram of symbool halen, zet die informatie dan in zichtbare tekst of in visueel verborgen tekst binnen het element.
2. Als het element eigenlijk een afbeelding is die uit tekst of symbolen bestaat, zoals een beoordeling met sterren, geef het dan `role="img"` en houd de `aria-label`.
3. Als het element eigenlijk interactief is, gebruik dan een echt bedieningselement zoals `<button>`, dat wel een naam mag hebben.
4. Als het label zichtbare tekst herhaalt, verwijder het dan gewoon.
5. Verwijder bij `role="none"` of `role="presentation"` de rol of het attribuut; een element kan niet tegelijk uit de semantiek zijn gehaald en een naam hebben.

## Voorbeelden

```html incorrect
<span aria-label="Beoordeling: 4 van 5">★★★★☆</span>
<p aria-label="Belangrijk">De betaling moet op de eerste van de maand binnen zijn.</p>
```

```html correct
<span role="img" aria-label="Beoordeling: 4 van 5">★★★★☆</span>
<p><strong>Belangrijk:</strong> De betaling moet op de eerste van de maand binnen zijn.</p>
```
