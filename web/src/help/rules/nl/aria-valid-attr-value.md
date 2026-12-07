---
title: Gebruik alleen toegestane waarden in ARIA-attributen
criteria: 4.1.2
---

## Wat het betekent

Een ARIA-attribuut op dit element heeft een waarde die de ARIA-specificatie niet toestaat. Elk ARIA-attribuut verwacht een bepaald soort waarde: `true` of `false`, één woord uit een vaste lijst, een getal, of de `id` van een ander element. Als de waarde niet past, negeren browsers het attribuut misschien of vallen ze terug op een standaardwaarde, zodat hulptechnologie verkeerde of ontbrekende informatie krijgt.

Typische oorzaken zijn een tikfout (`aria-expanded="ture"`), een woord uit de verkeerde lijst (`aria-live="on"`), of een verwijzing naar een `id` die niet op de pagina staat (`aria-controls="menu-1"` terwijl het menu een andere `id` heeft).

De automatische controle kan een waarde vergelijken met wat de specificatie toestaat en verwezen `id`-waarden opzoeken. Ze kan niet beoordelen of een geldige waarde overeenkomt met wat het bedieningselement echt doet, zoals `aria-expanded="false"` op een menu dat open is; test dat met hulptechnologie.

## Wie het treft

- Gebruikers van een schermlezer, die misschien de verkeerde toestand horen, zoals een ingeklapt menu dat als uitgevouwen wordt gemeld, of helemaal geen toestand.
- Gebruikers van een brailleleesregel en andere hulptechnologie die dezelfde eigenschappen leest.
- Gebruikers van spraakbesturing, als een kapotte verwijzing de naam weghaalt die ze zouden uitspreken.

## Hoe je het oplost

1. Vergelijk het gemelde attribuut met de waarden die ervoor zijn toegestaan. Booleaanse toestanden nemen `true` of `false`; tokens zoals `aria-live` nemen alleen woorden uit de lijst (`off`, `polite`, `assertive`).
2. Verbeter spelling en hoofdletters. Waarden worden in kleine letters geschreven.
3. Zorg bij attributen die naar andere elementen verwijzen (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`) dat elke genoemde `id` op de pagina bestaat. Scheid meerdere `id`-waarden met spaties, niet met komma's.
4. Als de waarde door een script wordt gezet, zorg dan dat het script nooit een lege string, `undefined` of `null` schrijft.
5. Verwijder een ARIA-attribuut liever helemaal dan het met een tijdelijke opvulwaarde te laten staan.

## Voorbeelden

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 artikelen in winkelwagen</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 artikelen in winkelwagen</div>
```
