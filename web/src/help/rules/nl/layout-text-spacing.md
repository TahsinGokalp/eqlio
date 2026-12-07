---
title: Houd tekst leesbaar met ruimere tekstafstand
criteria: 1.4.12
---

## Wat het betekent

Sommige mensen lezen makkelijker met meer ruimte tussen regels, alinea's, letters en woorden, en stellen die in met een browserextensie of een eigen stylesheet. De pagina mag dan geen content verliezen: er mag geen tekst worden afgesneden, en geen tekst mag over andere tekst heen lopen.

Tijdens de scan past een echte browser de afstand die het succescriterium noemt toe op elk element: regelhoogte 1,5 keer de lettergrootte, ruimte na alinea's 2 keer de lettergrootte, letterafstand 0,12 keer en woordafstand 0,16 keer. De controle vergelijkt de tekst ervoor en erna. Ze meldt een fout voor elk vak met verborgen overflow dat nu tekst afsnijdt die het eerst volledig toonde, meestal een vak met een vaste hoogte of breedte.

Tekst die met een beletselteken of een regelbegrenzing (line clamp) is ingekort, en tekst die nu over andere tekst heen loopt, blijven ter beoordeling: de volledige tekst kan elders beschikbaar zijn, of de overlap kan bedoeld zijn. De controle bekijkt de pagina zoals die laadt; controleer menu's, dialoogvensters en tooltips met de hand.

## Wie het treft

- Mensen met dyslexie of een visuele beperking die meer ruimte nodig hebben om te lezen.
- Mensen die eigen stylesheets of leeshulpmiddelen gebruiken.

## Hoe je het oplost

1. Geef vakken met tekst geen vaste `height`; gebruik `min-height` of laat ze meegroeien.
2. Vermijd `overflow: hidden` op vakken met tekst, tenzij de tekst op een andere manier volledig wordt getoond.
3. Bepaal de grootte van knoppen, tabbladen en labels met padding in plaats van vaste breedtes en hoogtes.
4. Laat ruimte voor langere regels in navigatie en kaarten, bijvoorbeeld door items te laten doorlopen op een nieuwe regel.
5. Test met een bookmarklet of extensie voor tekstafstand en controleer of alle tekst zichtbaar blijft.

## Voorbeelden

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
