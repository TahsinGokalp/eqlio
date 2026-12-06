---
title: Vervang server-side image maps door echte links
criteria: 2.1.1
---

## Wat het betekent

Een afbeelding in een link heeft het `ismap`-attribuut. Dat is een server-side image map: wanneer iemand op de afbeelding klikt, stuurt de browser de coördinaten van de klik naar de server, die dan bepaalt waarheen het gaat.

Omdat de bestemming afhangt van waar de muisaanwijzer terechtkomt, kunnen de gebieden van de afbeelding niet met een toetsenbord worden bereikt of gekozen. Hulptechnologie kan de gebieden ook niet opsommen, omdat de pagina niet zegt wat ze zijn of waar ze heen leiden.

## Wie het treft

- Toetsenbordgebruikers, die de link alleen als geheel kunnen volgen, zonder een gebied te kiezen.
- Gebruikers van een schermlezer, die niet weten dat de gebieden bestaan.
- Gebruikers van spraakbesturing of een schakelaar, die niet naar een precieze positie kunnen wijzen.
- Mensen met een tremor of beperkte fijne motoriek, die kleine klikgebieden moeilijk raken.

## Hoe je het oplost

1. Verwijder het `ismap`-attribuut en de link die ervan afhangt.
2. Vervang het door een client-side image map: een `<map>`-element met één `<area>` per gebied, elk met een `href` en een `alt` die de bestemming noemt. Koppel het met `usemap` aan de afbeelding.
3. Nog beter: bied de keuzes aan als een gewone lijst links naast de afbeelding, of bouw de afbeelding op uit losse elementen met links. Dat werkt op elk apparaat.
4. Geef de afbeelding zelf een tekstalternatief dat beschrijft wat ze toont.

De controle vindt het `ismap`-attribuut. Ze test niet of de vervangende links elke bestemming dekken die de oude map bood, dus vergelijk ze met de hand.

## Voorbeelden

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Verkoopregio's" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Verkoopregio's" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Regio Noord">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Regio Zuid">
</map>
```
