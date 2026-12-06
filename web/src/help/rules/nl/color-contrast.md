---
title: Laat tekst duidelijk afsteken tegen de achtergrond
criteria: 1.4.3
---

## Wat het betekent

De kleur van deze tekst en de kleur erachter liggen te dicht bij elkaar. WCAG meet het verschil als een contrastverhouding, van 1:1 (geen verschil) tot 21:1 (zwart op wit). Normale tekst heeft minstens 4,5:1 nodig. Grote tekst heeft minstens 3:1 nodig; groot betekent 24 CSS-pixels of meer, of ongeveer 18,7 pixels of meer als hij vet is.

Tekst onder deze verhoudingen is voor veel mensen moeilijk of onmogelijk te lezen, vooral op een telefoon in de zon of op een slecht scherm.

De automatische controle berekent de verhouding uit de berekende kleuren. Ze kan de achtergrond niet altijd bepalen: tekst over afbeeldingen, kleurverlopen, halfdoorzichtige lagen of pseudo-elementen wordt misschien gemeld als iets wat beoordeeld moet worden, in plaats van als duidelijk geslaagd of mislukt. Controleer die met het oog en een kleurkiezer. Uitgeschakelde bedieningselementen, logo's en puur decoratieve tekst zijn uitgezonderd.

## Wie het treft

- Slechtziende mensen, die sterk contrast nodig hebben om letters van elkaar te onderscheiden.
- Mensen met een kleurenzienstoornis, voor wie sommige kleurparen veel dichter bij elkaar lijken te liggen dan voor anderen.
- Ouderen, bij wie de contrastgevoeligheid met de leeftijd vaak afneemt.
- Iedereen die leest in fel licht of op een donker of minder goed scherm.

## Hoe je het oplost

1. Zoek de tekstkleur en de werkelijke achtergrondkleur erachter, inclusief eventuele overlays.
2. Maak de tekst donkerder of de achtergrond lichter (of andersom in donkere thema's) totdat de verhouding 4,5:1 bereikt, of 3:1 voor grote tekst.
3. Controleer elke toestand: bij aanwijzen met de muis, bij focus, bezochte links, placeholders en foutmeldingen tellen allemaal mee als ze tekst bevatten.
4. Zet bij tekst op afbeeldingen een effen of halfdoorzichtige achtergrond achter de tekst, in plaats van te vertrouwen op een deel van de foto dat toevallig donker is.
5. Werk de kleurtokens in je designsysteem bij, zodat de oplossing overal tegelijk geldt.
6. Mik iets boven het minimum; afronding en anti-aliasing kunnen dunne letters lichter laten lijken dan de getallen doen vermoeden.

## Voorbeelden

```html incorrect
<p style="color: #999999; background: #ffffff;">Gratis retourneren binnen 30 dagen.</p>
<button style="color: #ffffff; background: #7fb2f0;">Doorgaan</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Gratis retourneren binnen 30 dagen.</p>
<button style="color: #ffffff; background: #1f5fae;">Doorgaan</button>
```
