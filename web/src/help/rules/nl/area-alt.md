---
title: Geef elk klikbaar gebied van een image map een tekstalternatief
criteria: 2.4.4, 4.1.2
---

## Wat het betekent

Een image map verdeelt één afbeelding in meerdere klikbare gebieden, elk vastgelegd met een `<area>`-element met een `href`. Minstens één van die gebieden heeft geen tekst die hulptechnologie als naam kan gebruiken: het heeft geen `alt`-attribuut of de `alt` is leeg, en er is ook geen `aria-label` of `aria-labelledby` die het gat opvult.

Elke `<area>` gedraagt zich als een link. Zonder naam leest een schermlezer misschien de bestandsnaam of de URL voor, of kondigt hij alleen "link" aan, zodat de gebruiker niet weet waar de link naartoe gaat. De `alt` van de bovenliggende `<img>` geeft de gebieden geen naam; elk gebied heeft een eigen naam nodig.

De controle vindt een gebied zonder enige naam. Ze kan niet beoordelen of de tekst die je schreef echt past bij het gebied dat hij beschrijft, dus lees de alternatieven na naast de afbeelding.

## Wie het treft

- Gebruikers van een schermlezer of brailleleesregel, die elk gebied als link horen en de naam nodig hebben om er een te kiezen.
- Gebruikers van spraakbesturing, die een zichtbare of uitgesproken naam nodig hebben om het juiste gebied te activeren.
- Mensen die surfen met afbeeldingen uitgeschakeld, die in plaats van de afbeelding misschien alleen de linktekst zien.

## Hoe je het oplost

1. Zoek elke `<area>` met een `href` binnen de `<map>`.
2. Geef elk gebied een `alt` die zegt waar de link naartoe gaat of wat hij doet, zoals de naam van het gebied of de pagina die opent.
3. Maak elke naam onderscheidend genoeg om de gebieden uit elkaar te houden als ze los van de context in een lijst staan.
4. Houd ook de `alt` op de `<img>`; die beschrijft de afbeelding als geheel, bijvoorbeeld "Plattegrond van de afdelingen van de winkel".
5. Als de gebieden eenvoudige vormen zijn, overweeg dan de image map te vervangen door gewone links over de afbeelding, of door een eenvoudige lijst met links ernaast. Dat is vaak makkelijker op te maken en werkt beter op kleine schermen.
6. Een `<area>` zonder `href` is geen link en wordt door deze regel niet gecontroleerd.

## Voorbeelden

```html incorrect
<img src="/images/floor-plan.png" alt="Plattegrond van de winkel" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Plattegrond van de winkel" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Afdeling tuin">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Afdeling keuken">
</map>
```
