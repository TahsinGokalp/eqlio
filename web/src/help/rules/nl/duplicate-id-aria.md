---
title: Gebruik unieke id's voor elementen waarnaar labels en ARIA verwijzen
criteria: 4.1.2
---

## Wat het betekent

Twee of meer elementen op de pagina hebben dezelfde `id`, en die `id` wordt gebruikt door een `<label for>` of een ARIA-attribuut zoals `aria-labelledby`, `aria-describedby` of `aria-controls`. Een `id` hoort precies één element aan te wijzen. Als dat niet zo is, kiest de browser er maar één, meestal het eerste, en komt de verwijzing misschien bij het verkeerde element terecht.

Het resultaat is een formulierveld dat het verkeerde label krijgt, een knop die wordt beschreven door een bericht dat er niets mee te maken heeft, of een bedieningselement dat naar het verkeerde paneel verwijst. Op het scherm lijkt niets mis, maar hulptechnologie vertelt gebruikers iets anders dan wat ze zien.

De automatische controle vindt de herhaalde `id`-waarden waarnaar wordt verwezen. Ze kan niet weten welk element het bedoelde doel was; dat moet je aan de hand van de content bepalen.

## Wie het treft

- Gebruikers van een schermlezer, die misschien een label of beschrijving horen die bij een ander veld hoort.
- Gebruikers van spraakbesturing, die het zichtbare label uitspreken en merken dat de browser het veld een andere naam heeft gegeven.
- Mensen die op een label klikken om een veld de focus te geven of aan te vinken, als de klik bij een ander veld terechtkomt.

## Hoe je het oplost

1. Zoek op de pagina naar elke gemelde `id` en vind elk element dat hem gebruikt.
2. Geef elk element een eigen `id`, en werk de waarden van `for`, `aria-labelledby`, `aria-describedby` of `aria-controls` bij die ernaar verwijzen.
3. Als dezelfde component meer dan eens voorkomt, genereer `id`-waarden dan in code (bijvoorbeeld met een teller of een hulpfunctie van het framework) in plaats van ze vast in te voeren.
4. Controleer of verborgen kopieën, zoals een mobiele en een desktopversie van hetzelfde formulier, geen `id`-waarden hergebruiken.
5. Test de verbeterde velden met een schermlezer om te bevestigen dat elk veld het juiste label aankondigt.

## Voorbeelden

```html incorrect
<label for="qty">Aantal mokken</label>
<input id="qty" type="number">
<label for="qty">Aantal borden</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Aantal mokken</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Aantal borden</label>
<input id="qty-plates" type="number">
```
