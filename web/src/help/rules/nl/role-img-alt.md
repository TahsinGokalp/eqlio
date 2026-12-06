---
title: Geef elementen die als afbeelding zijn gemarkeerd een naam
criteria: 1.1.1
---

## Wat het betekent

Een element heeft `role="img"` maar geen tekstalternatief: het heeft geen `aria-label`, geen `aria-labelledby` en geen `title`. De rol vertelt hulptechnologie dat ze het element en alles erin als één afbeelding moet behandelen, dus tekst of kindelementen erin zijn verborgen. Zonder naam meldt een schermlezer "afbeelding" en verder niets.

Dit gebeurt vaak bij pictogrammen die in CSS zijn getekend, achtergrondafbeeldingen, sterrenbeoordelingen, emoji en groepen vormen die samen één afbeelding vormen.

## Wie het treft

- Blinde en slechtziende mensen die een schermlezer of brailleleesregel gebruiken.
- Gebruikers van spraakbesturing, die een naam nodig hebben om naar de afbeelding te verwijzen.
- Mensen die tools gebruiken die de inhoud van de pagina voorlezen.

## Hoe je het oplost

1. Voeg `aria-label` toe met een korte beschrijving van wat de afbeelding de gebruiker vertelt, zoals "Beoordeeld met 4 van de 5".
2. Beschrijft zichtbare tekst op de pagina haar al, gebruik dan `aria-labelledby` met de `id` van die tekst.
3. Is het element decoratief, verwijder dan `role="img"` en verberg het met `aria-hidden="true"` in plaats van het een lege naam te geven.
4. Is het element een echte afbeelding, overweeg dan een `<img>`-element met `alt` in plaats van een rol.
5. Vertrouw niet alleen op `title`: die wordt niet getoond aan toetsenbord- of aanraakgebruikers en sommige schermlezers negeren hem.

De controle kan zien of er een naam is. Ze kan niet zien of de naam zegt wat een ziende gebruiker uit de afbeelding haalt; een persoon moet dat controleren.

## Voorbeelden

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Beoordeeld met 4 van de 5"></div>
<span role="img" aria-label="Feest">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
