---
title: Verberg niet de hele pagina voor hulptechnologie
criteria: 1.3.1, 4.1.2
---

## Wat het betekent

Het `<body>`-element heeft `aria-hidden="true"`. Dat attribuut haalt een element en alles daarbinnen uit de toegankelijkheidsboom, dus op de body verbergt het de hele pagina. Ziende gebruikers zien en gebruiken nog steeds alles, maar een schermlezer vindt niets om voor te lezen, of gedraagt zich onvoorspelbaar als de gebruiker met Tab naar bedieningselementen gaat waarvan hem is verteld dat ze niet bestaan.

Dit gebeurt vaak per ongeluk. Scripts voor dialoogvensters en menu's zetten soms `aria-hidden` op de achtergrond om schermlezergebruikers in een open dialoogvenster te houden, en door een fout of een dialoogvenster dat tussen de directe kinderen van de body staat, raakt de body zelf verborgen. Soms blijft het attribuut achter nadat het dialoogvenster is gesloten.

De controle vindt het attribuut op de body op het moment dat de pagina werd getest. Als het alleen in bepaalde toestanden verschijnt, test die toestanden dan ook.

## Wie het treft

- Gebruikers van een schermlezer, die misschien een lege pagina of helemaal geen content krijgen.
- Gebruikers van een brailleleesregel, om dezelfde reden.
- Gebruikers van spraakbesturing, wier hulpmiddelen misschien geen links of knoppen vinden om te activeren.

## Hoe je het oplost

1. Verwijder `aria-hidden` van `<body>`. Daar is geen juist gebruik voor.
2. Als een script het toevoegt, zoek dan de code (vaak een bibliotheek voor modale vensters, schuifpanelen of menu's) en pas die aan zodat ze de content achter het dialoogvenster aanpakt, niet de body.
3. Om focus en voorlezen binnen een open modaal dialoogvenster te houden, kun je het `inert`-attribuut gebruiken op de paginacontent buiten het dialoogvenster, of een native `<dialog>` die met `showModal()` wordt geopend, wat dit voor je regelt.
4. Plaats dialoogvensters buiten de wrapper van de hoofdcontent, zodat die wrapper verborgen of inert kan worden gemaakt zonder dat het dialoogvenster wordt geraakt.
5. Zorg dat alles wat je toevoegt als een dialoogvenster opent, weer wordt verwijderd als het sluit.

## Voorbeelden

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Inloggen">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Inloggen">…</div>
</body>
```
