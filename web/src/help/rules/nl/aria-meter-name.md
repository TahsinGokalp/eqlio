---
title: Geef elke meter een naam
criteria: 1.1.1
---

## Wat het betekent

Een element met `role="meter"` heeft geen toegankelijke naam. Een meter toont een meetwaarde binnen een bekend bereik, zoals schijfgebruik, batterijniveau of wachtwoordsterkte. Visueel vertellen de balk en de kleur het verhaal, maar hulptechnologie kan alleen het getal melden, dus zonder naam zegt een schermlezer iets als "meter, 70 procent" zonder aan te geven wat er wordt gemeten.

Als een pagina meer dan één meter heeft, wordt het probleem groter: de gebruiker hoort meerdere getallen en kan ze niet uit elkaar houden.

De controle vindt meters zonder enige naam. Ze kan niet beoordelen of de naam die je toevoegt de meting goed uitlegt, of dat de waarde zelf op een bruikbare manier wordt gemeld.

## Wie het treft

- Gebruikers van een schermlezer, die een waarde horen zonder te weten waarop die slaat.
- Gebruikers van een brailleleesregel, die hetzelfde kale getal krijgen.
- Mensen met een cognitieve beperking die voorleeshulpmiddelen gebruiken om graphics op het scherm te begrijpen.

## Hoe je het oplost

1. Als de meter een zichtbaar label heeft, geef het label dan een `id` en verwijs ernaar met `aria-labelledby` op de meter.
2. Als er geen zichtbaar label is, voeg dan een `aria-label` toe die de meting benoemt, zoals "Gebruikte opslag".
3. Overweeg in plaats daarvan het native `<meter>`-element, gelabeld met een `<label for>`.
4. Als het kale getal op zich niet veel zegt, voeg dan `aria-valuetext` toe met een leesbare versie, bijvoorbeeld "7 van 10 GB".
5. Gebruik geen meter voor de voortgang van een taak; daarvoor is `progressbar` bedoeld.

## Voorbeelden

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Gebruikte opslag</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 van 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
