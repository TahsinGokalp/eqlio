---
title: Geef ingesloten objecten een tekstalternatief
criteria: 1.1.1
---

## Wat het betekent

Een `<object>`-element heeft geen tekstalternatief. Het heeft geen `aria-label`, `aria-labelledby` of `title`, en geen leesbare vervangende inhoud tussen de tags. Een schermlezer kan alleen zeggen dat er iets is ingesloten, niet wat het is.

`<object>` wordt gebruikt om bijvoorbeeld pdf's, afbeeldingen, SVG-bestanden of oudere plug-in-content in te sluiten. Wat het ook toont: mensen die het niet kunnen zien, of bij wie de browser het niet kan weergeven, moeten weten wat het bevat en hoe ze er op een andere manier bij kunnen.

## Wie het treft

- Blinde en slechtziende mensen die een schermlezer of brailleleesregel gebruiken.
- Mensen bij wie de browser of het apparaat de ingesloten content niet kan weergeven.
- Gebruikers van spraakbesturing, die een naam nodig hebben om naar de content te verwijzen.

## Hoe je het oplost

1. Geef het `<object>` een korte naam met `aria-label`, of laat `aria-labelledby` verwijzen naar een zichtbare kop of een bijschrift.
2. Zet vervangende inhoud tussen de openings- en sluittag, zoals een zin die de content beschrijft en een link om haar te downloaden. Browsers tonen die wanneer ze het object niet kunnen weergeven.
3. Link bij een ingesloten document er ook direct naar, zodat mensen het kunnen openen in een programma dat bij ze past.
4. Is het object puur decoratief, geef het dan `role="presentation"` of `role="none"`, zodat het wordt genegeerd; dat komt zelden voor.
5. Gebruik waar het kan een geschikter element: `<img>` met `alt` voor afbeeldingen, `<video>` voor video.

De controle kan zien dat er een naam of vervangende tekst is. Een persoon moet beoordelen of die de content echt beschrijft.

## Voorbeelden

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Jaarverslag 2025">
  <p>Je browser kan deze pdf niet tonen.
    <a href="/reports/annual-2025.pdf">Download het jaarverslag 2025 (pdf, 2 MB)</a>.</p>
</object>
```
