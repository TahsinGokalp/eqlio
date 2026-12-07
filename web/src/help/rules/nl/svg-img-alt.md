---
title: Geef SVG-afbeeldingen een tekstalternatief
criteria: 1.1.1
---

## Wat het betekent

Een `<svg>`-element heeft `role="img"` (of een vergelijkbare afbeeldingsrol) maar geen tekstalternatief. Het heeft geen `<title>` als kindelement, geen `aria-label` en geen `aria-labelledby`. De rol vertelt hulptechnologie dat ze de tekening als één afbeelding moet behandelen, dus een schermlezer meldt "afbeelding" zonder te zeggen wat ze toont.

Inline SVG wordt gebruikt voor logo's, pictogrammen, grafieken en illustraties. Heeft de tekening betekenis, dan moet die betekenis als tekst beschikbaar zijn.

## Wie het treft

- Blinde en slechtziende mensen die een schermlezer of brailleleesregel gebruiken.
- Gebruikers van spraakbesturing, wanneer de SVG de enige inhoud van een link of knop is.
- Mensen die tools gebruiken die de inhoud van de pagina voorlezen.

## Hoe je het oplost

1. Voeg een `<title>` met een korte beschrijving toe als eerste kindelement van de `<svg>`, of voeg `aria-label` toe aan de `<svg>`.
2. Beschrijft een zichtbaar bijschrift haar al, laat `aria-labelledby` dan naar de `id` van dat bijschrift verwijzen.
3. Houd bij een grafiek of diagram de naam kort en geef de volledige details in tekst ernaast of in een tabel.
4. Is de SVG decoratief of herhaalt ze zichtbare tekst ernaast, verwijder dan `role="img"` en voeg in plaats daarvan `aria-hidden="true"` toe.
5. In een link of knop moet de naam de actie beschrijven, zoals "Zoeken", niet de vorm, zoals "Vergrootglas".

De controle kan zien dat er een naam is. Ze kan niet zien of de naam bij de afbeelding past; een persoon moet dat beoordelen.

## Voorbeelden

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Waarschuwing</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
