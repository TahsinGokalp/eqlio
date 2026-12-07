---
title: Geef elke tooltip leesbare tekst
criteria: 4.1.2
---

## Wat het betekent

Een element met `role="tooltip"` heeft geen toegankelijke naam. Een tooltip bestaat alleen om een kort stukje tekst te bevatten, dus als hij leeg is, of als de inhoud voor hulptechnologie is verborgen, bereikt de extra informatie die hij moest geven schermlezergebruikers nooit.

Tooltips worden vaak pas vlak voordat ze verschijnen door een script gevuld, of bevatten alleen een pictogram. Als de controle draait terwijl de tooltip leeg is, of als de tekst ergens staat waar hulptechnologie niet bij kan, meldt ze dit probleem.

De controle ziet dat de tooltip geen naam heeft. Ze kan niet beoordelen of het bedieningselement dat de tooltip opent er echt naar verwijst, of dat de tekst nuttig is; controleer dat zelf.

## Wie het treft

- Gebruikers van een schermlezer, die hints, sneltoetsen of aanwijzingen bij velden missen die ziende gebruikers bij het aanwijzen met de muis zien.
- Toetsenbordgebruikers die hulptechnologie nodig hebben om de tooltip voor te lezen als een bedieningselement de focus krijgt.
- Mensen met een cognitieve beperking, die baat hebben bij de extra uitleg als die zowel zichtbaar is als wordt aangekondigd.

## Hoe je het oplost

1. Zet de tekst van de tooltip in het element met `role="tooltip"`. Gewone tekstinhoud is de betrouwbaarste bron van een naam.
2. Als de tooltip visueel compact moet blijven, kun je in plaats daarvan `aria-label` of `aria-labelledby` gebruiken, maar gewone tekstinhoud is meestal beter.
3. Zet geen `aria-hidden="true"` op de tooltip of op de tekst ervan.
4. Verbind de tooltip met het bedieningselement dat hij beschrijft via `aria-describedby` op dat bedieningselement, verwijzend naar de `id` van de tooltip. Anders heeft de tekst wel een naam, maar wordt hij nooit op het juiste moment aangekondigd.
5. Als je script de tooltip later vult, zorg dan dat hij nooit leeg in de pagina achterblijft; verwijder hem of laat de tekst staan.
6. Gebruik tooltips alleen voor korte hints die niet essentieel zijn. Informatie die mensen nodig hebben om een taak af te ronden, hoort in de pagina zelf.

## Voorbeelden

```html incorrect
<button aria-describedby="tip-save">Opslaan</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Opslaan</button>
<div role="tooltip" id="tip-save">Slaat een concept op. Druk op elk moment op Ctrl+S om op te slaan.</div>
```
