---
title: Geef elke link tekst die zegt waar hij heen gaat
criteria: 2.4.4, 4.1.2
---

## Wat het betekent

Een link heeft geen toegankelijke naam. Hij bevat misschien alleen een afbeelding zonder `alt`-tekst, een pictogramfont of SVG zonder label, of helemaal niets. Een schermlezer meldt dan "link" en misschien het adres, en de gebruiker kan op geen enkele manier weten waar hij heen leidt.

Links zijn een van de belangrijkste manieren waarop mensen zich door een site bewegen. Gebruikers van een schermlezer roepen vaak een lijst van alle links op een pagina op en kiezen er een uit, dus elke linknaam moet duidelijk zijn, het liefst ook buiten de context.

De controle kan links vinden die helemaal geen naam hebben. Ze kan niet beoordelen of een naam als "Klik hier" of "Meer" duidelijk genoeg is; die doorstaan de controle, maar een persoon moet ze nakijken, vooral wanneer meerdere links op de pagina dezelfde vage tekst hebben.

## Wie het treft

- Gebruikers van een schermlezer, die niets bruikbaars horen wanneer ze de link bereiken.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken om de link te volgen.
- Slechtziende toetsenbordgebruikers, die misschien inzoomen en maar een deel van de context rond een link zien.
- Mensen met een cognitieve beperking, die baat hebben bij linktekst die duidelijk zegt wat de bestemming is.

## Hoe je het oplost

1. Zet beschrijvende tekst in het `<a>`-element: "Download het jaarverslag 2024" in plaats van "Downloaden".
2. Geef bij een afbeeldingslink de `<img>` een `alt` die de bestemming of actie beschrijft.
3. Voeg bij een pictogramlink visueel verborgen tekst toe in de link, of een `aria-label` op de `<a>`, en verberg het pictogram zelf met `aria-hidden="true"`.
4. Vermijd meerdere links met dezelfde tekst die naar verschillende plekken gaan. Maak elke link specifiek, of voeg context toe die deel van de naam is.
5. Verwijder lege `<a>`-elementen die van templates of ankers zijn overgebleven.
6. Zorg dat de link een `href` heeft; een `<a>` zonder `href` is helemaal geen link.

## Voorbeelden

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Je account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Bibliotheek Lakeside, startpagina"></a>
```
