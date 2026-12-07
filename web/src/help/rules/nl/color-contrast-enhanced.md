---
title: Geef tekst een sterker contrast met de achtergrond
criteria: 1.4.6
---

## Wat het betekent

De kleur van deze tekst en de kleur erachter liggen niet ver genoeg uit elkaar voor niveau AAA. Niveau AA vraagt een contrastverhouding van minstens 4,5:1 voor normale tekst en 3:1 voor grote tekst; niveau AAA vraagt minstens 7:1 voor normale tekst en 4,5:1 voor grote tekst. Grote tekst is 24 CSS-pixels of meer, of ongeveer 18,7 pixels of meer als hij vet is.

Tekst die aan AA maar niet aan AAA voldoet, is voor veel mensen leesbaar, maar moeilijker te lezen voor mensen met een lagere contrastgevoeligheid, bijvoorbeeld veel slechtziende mensen.

De automatische controle berekent de verhouding uit de berekende kleuren. Ze kan de achtergrond niet altijd bepalen: tekst op afbeeldingen, kleurverlopen, halfdoorzichtige lagen of pseudo-elementen wordt misschien gemeld als iets wat beoordeeld moet worden, in plaats van als geslaagd of mislukt. Controleer die met het oog en een kleurkiezer. Uitgeschakelde bedieningselementen, logo's en puur decoratieve tekst zijn uitgezonderd.

Dit is een succescriterium van niveau AAA. WCAG raadt niet aan om AAA als algemeen beleid voor hele sites te eisen, en bevindingen van deze regel veranderen de score niet.

## Wie het treft

- Slechtziende mensen, die sterk contrast nodig hebben om letters van elkaar te onderscheiden.
- Mensen met een kleurenzienstoornis, voor wie sommige kleurparen dichter bij elkaar liggen dan voor anderen.
- Ouderen, bij wie de contrastgevoeligheid met de leeftijd vaak afneemt.
- Iedereen die leest in fel licht of op een donker of minder goed scherm.

## Hoe je het oplost

1. Zoek de kleur van de tekst en de werkelijke achtergrondkleur erachter, inclusief eventuele lagen erboven.
2. Maak de tekst donkerder of de achtergrond lichter (of andersom in donkere thema's) totdat de verhouding 7:1 bereikt, of 4,5:1 voor grote tekst.
3. Controleer elke toestand: bij aanwijzen met de muis, bij focus, bezochte links, placeholders en foutmeldingen tellen ook mee als ze tekst bevatten.
4. Zet bij tekst op afbeeldingen een effen of halfdoorzichtige achtergrond achter de tekst.
5. Werk de kleurvariabelen van je designsysteem bij, zodat de oplossing overal tegelijk geldt.

## Voorbeelden

```html incorrect
<p style="color: #767676; background: #ffffff;">Gratis retourneren binnen 30 dagen.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Gratis retourneren binnen 30 dagen.</p>
```
