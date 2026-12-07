---
title: Laat headers-attributen naar kopcellen in dezelfde tabel verwijzen
criteria: 1.3.1
---

## Wat het betekent

Een tabelcel heeft een `headers`-attribuut, maar een of meer `id`-waarden erin komen niet overeen met een cel in dezelfde tabel. De `id` is misschien verkeerd gespeld, hoort bij een cel in een andere tabel, ontbreekt helemaal, of verwijst terug naar de cel zelf.

Het `headers`-attribuut somt de kopcellen op die een datacel beschrijven, zodat een schermlezer ze kan melden terwijl de gebruiker door de tabel beweegt. Is die koppeling gebroken, dan hoort de gebruiker de verkeerde koppen of geen, en raakt hij of zij kwijt wat een waarde betekent.

## Wie het treft

- Gebruikers van een schermlezer, die op gemelde koppen vertrouwen om elke waarde te begrijpen.
- Gebruikers van een brailleleesregel, die één cel tegelijk lezen.
- Mensen die tools gebruiken die tabellen naar andere vormen omzetten, zoals leesmodi.

## Hoe je het oplost

1. Controleer voor elke `id` in het `headers`-attribuut of er in dezelfde tabel een kopcel met precies die `id` bestaat. Waarden zijn hoofdlettergevoelig en worden door spaties gescheiden.
2. Verbeter verkeerd gespelde waarden en verwijder waarden die niet meer bestaan.
3. Zorg dat een cel niet haar eigen `id` noemt.
4. Geef elke kopcel een unieke `id`, en gebruik `<th>` voor die cellen.
5. Bij een eenvoudige tabel met één rij kolomkoppen en misschien één kolom rijkoppen kun je `headers` meestal weghalen en in plaats daarvan `<th>` met `scope` gebruiken.

De controle bevestigt dat de verwijzingen kloppen. Ze kan niet zien of de gekozen koppen de juiste zijn voor elke cel, dus lees de tabel met een schermlezer of controleer de koppeling met de hand.

## Voorbeelden

```html incorrect
<table>
  <tr><th id="item">Artikel</th><th id="price">Prijs</th></tr>
  <tr><td headers="itme">Thee</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Artikel</th><th id="price">Prijs</th></tr>
  <tr><td headers="item">Thee</td><td headers="price">3,50</td></tr>
</table>
```
