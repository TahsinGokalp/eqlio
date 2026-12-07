---
title: Geef de samenvatting van elk uitklapbaar gedeelte zichtbare tekst
criteria: 4.1.2
---

## Wat het betekent

Een `<summary>`-element, de klikbare kop van een `<details>`-gedeelte, heeft geen tekst die hulptechnologie kan lezen. Het bevat misschien alleen een pictogram, een afbeelding zonder tekstalternatief, of helemaal niets.

De `<summary>` werkt als een knop die het gedeelte opent en sluit. Zonder naam meldt een schermlezer een uitklapbaar bedieningselement, maar kan hij niet zeggen wat het opent, dus de gebruiker moet elk gedeelte openen om te ontdekken wat erin staat.

## Wie het treft

- Gebruikers van een schermlezer, die een bedieningselement zonder naam horen.
- Gebruikers van spraakbesturing, die niets hebben om uit te spreken om het bedieningselement te activeren.
- Ziende gebruikers, wanneer een onverklaard pictogram het enige is wat ze zien.

## Hoe je het oplost

1. Zet korte, zichtbare tekst in de `<summary>` die zegt wat het gedeelte bevat, zoals "Verzendkosten".
2. Bevat de `<summary>` een afbeelding, geef die afbeelding dan een tekstalternatief, bijvoorbeeld een `alt` op `<img>`.
3. Is een pictogram naast de tekst alleen decoratie, verberg het dan met `aria-hidden="true"`.
4. Voeg alleen wanneer zichtbare tekst niet kan `aria-label` toe aan de `<summary>`; zichtbare tekst is voor iedereen duidelijker.
5. Zorg dat elke samenvatting op de pagina anders is, zodat mensen de gedeelten uit elkaar kunnen houden.

De controle kan zien of de `<summary>` een naam heeft. Of die naam de verborgen content beschrijft, moet een persoon beoordelen.

## Voorbeelden

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Bestellingen boven 50 euro worden gratis verzonden.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Verzendkosten</summary>
  <p>Bestellingen boven 50 euro worden gratis verzonden.</p>
</details>
```
