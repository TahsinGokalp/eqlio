---
title: Maak bedieningselementen groot genoeg, of laat er ruimte omheen
criteria: 2.5.8
---

## Wat het betekent

Bedieningselementen die klein zijn en dicht bij elkaar staan, zijn makkelijk te missen en makkelijk per ongeluk te raken. Een bedieningselement moet minstens 24 bij 24 CSS-pixels zijn, of genoeg ruimte om zich heen hebben: een cirkel van 24 CSS-pixels op het midden mag geen ander bedieningselement raken, en ook niet de cirkel van een ander klein bedieningselement.

De eigen regel `target-size` van de regelengine meet focusbare bedieningselementen zoals links en knoppen. Deze controle meet de klikbare elementen die de engine niet beoordeelt, zoals elementen met een klikhandler of een aanwijzercursor die niet focusbaar zijn, en laat elk element dat de engine beoordeelde aan de engine over, zodat geen bedieningselement dubbel wordt geteld. Ze meldt geen links in een zin, waarvan de regel tekst de grootte bepaalt, en geen bedieningselementen met genoeg ruimte eromheen.

Ze meldt een fout voor een klein bedieningselement met een rol, een klikhandler of een tabindex. Ter beoordeling blijven een formulierveld dat de browser zelf tekent (de user-agent-uitzondering van het succescriterium), een veld met een label waarop je in plaats daarvan kunt klikken, en een element dat alleen aan zijn aanwijzercursor als klikbaar te herkennen is. Over de andere uitzonderingen, een ander bedieningselement op dezelfde pagina dat hetzelfde doet en groot genoeg is, en een grootte die essentieel is, moet een persoon beslissen.

## Wie het treft

- Mensen met een tremor of beperkte fijne motoriek.
- Mensen die een touchscreen, een hoofdmuis of andere aanwijsapparaten gebruiken.
- Iedereen die onderweg een apparaat gebruikt.

## Hoe je het oplost

1. Maak pictogramknoppen en andere kleine bedieningselementen minstens 24 bij 24 CSS-pixels, bijvoorbeeld met `min-width`, `min-height` of padding.
2. Laat ruimte tussen kleine bedieningselementen, zodat hun cirkels van 24 pixels elkaar niet raken.
3. Gebruik echte `button`- en `a`-elementen in plaats van klikbare `div`- of `span`-elementen; die werken ook met het toetsenbord.
4. Maak het label van een selectievakje of keuzerondje met een `label`-element deel van het klikbare gebied.

## Voorbeelden

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
