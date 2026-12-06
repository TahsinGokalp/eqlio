---
title: Geef elk tabblad een toegankelijke naam
criteria: 4.1.2
---

## Wat het betekent

Een element met `role="tab"` heeft geen toegankelijke naam. Een tabblad is het bedieningselement waarmee mensen wisselen tussen de panelen van een reeks tabbladen, dus zonder naam kondigt een schermlezer alleen "tabblad, 2 van 4" aan, en moet de gebruiker raden wat elk tabblad opent.

Dit gebeurt meestal als een tabblad alleen een pictogram toont, als de tekst ervan voor hulptechnologie is verborgen, of als `aria-labelledby` verwijst naar een `id` die niet op de pagina bestaat.

De automatische controle ziet dat een naam ontbreekt. Ze kan niet beoordelen of een gevonden naam duidelijk is, dus controleer of de naam van elk tabblad past bij de kop of de inhoud van het paneel dat het bedient.

## Wie het treft

- Gebruikers van een schermlezer, die elk tabblad zonder label aangekondigd horen en de panelen niet uit elkaar kunnen houden.
- Gebruikers van spraakbesturing, die een zichtbare naam nodig hebben om uit te spreken als ze van tabblad willen wisselen.
- Mensen die een brailleleesregel gebruiken, die dezelfde lege aankondiging als tekst krijgen.

## Hoe je het oplost

1. Zet zichtbare tekst in elk element met `role="tab"`. Dat is de eenvoudigste en robuustste oplossing, en ziende gebruikers hebben er ook baat bij.
2. Als een tabblad alleen een pictogram toont, voeg dan `aria-label` met een korte naam toe, of zet visueel verborgen tekst in het tabblad. Markeer het pictogram zelf met `aria-hidden="true"`, zodat het niet twee keer wordt voorgelezen.
3. Als je `aria-labelledby` gebruikt, zorg dan dat elke `id` die het noemt bestaat en tekst bevat.
4. Houd namen van tabbladen kort en onderscheidend. Twee tabbladen met de naam "Details" in dezelfde reeks zijn even verwarrend als helemaal geen namen.
5. Zorg dat de zichtbare tekst en de toegankelijke naam overeenkomen, of dat de naam in elk geval met de zichtbare woorden begint, zodat gebruikers van spraakbesturing kunnen zeggen wat ze zien.
6. Controleer meteen de rest van het patroon: de tabbladen staan in een element met `role="tablist"`, en elk tabblad verwijst met `aria-controls` naar zijn paneel.

## Voorbeelden

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Overzicht"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Instellingen</button>
</div>
```
