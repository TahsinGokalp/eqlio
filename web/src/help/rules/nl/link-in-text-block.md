---
title: Laat links in tekst opvallen door meer dan kleur
criteria: 1.4.1
---

## Wat het betekent

Een link staat in een alinea of ander tekstblok, en het enige wat hem van de woorden eromheen onderscheidt, is zijn kleur. Hij heeft geen onderstreping, geen vet lettertype, geen rand of ander visueel kenmerk. Mensen die de twee kleuren niet uit elkaar kunnen houden, zien een gewone zin en kunnen op geen enkele manier weten dat een deel ervan klikbaar is.

Kleur alleen kan alleen werken als het contrast tussen de linkkleur en de kleur van de lopende tekst minstens 3:1 is, en de link dan een kenmerk krijgt dat niet van kleur afhangt, zoals een onderstreping, wanneer de muis erboven hangt of hij de focus heeft. De meeste linkkleuren die subtiel moeten ogen, halen dat contrast niet.

De controle vergelijkt de kleuren en zoekt naar gangbare visuele kenmerken. Ze kan niet altijd elke opmaaktechniek zien, zoals achtergrondafbeeldingen of pseudo-elementen, dus een persoon moet misschien bevestigen of een gemelde link echt moeilijk te herkennen is.

## Wie het treft

- Mensen met een kleurenzienstoornis, die het verschil in tint misschien niet zien.
- Slechtziende mensen, of iedereen die op een donker scherm of een scherm met schittering leest.
- Oudere gebruikers, bij wie het waarnemen van contrast vaak minder is.
- Mensen met een cognitieve beperking, die baat hebben bij duidelijke, vertrouwde linkstijlen.

## Hoe je het oplost

1. Onderstreep links in lopende tekst. Dat is het eenvoudigste en meest begrepen kenmerk.
2. Moet het ontwerp onderstrepingen vermijden, gebruik dan een ander zichtbaar verschil dat niet van kleur afhangt, zoals vet lettertype samen met een contrast van 3:1 tegen de lopende tekst, plus een onderstreping of outline bij hover en focus.
3. Haal de onderstreping niet weg met `text-decoration: none` zonder er een ander kenmerk voor in de plaats te zetten.
4. Controleer ook de kleuren van bezochte links; die hebben dezelfde aanpak nodig.
5. Links die op zichzelf staan, zoals navigatiemenu's of knoppen, vallen niet onder deze regel, omdat hun plek al laat zien dat ze interactief zijn.

## Voorbeelden

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
