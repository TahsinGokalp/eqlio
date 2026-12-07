---
title: Zorg dat elke tabelkop gegevens labelt
criteria: 1.3.1
---

## Wat het betekent

Een datatabel heeft een kopcel, gemarkeerd met `<th>` of een koprol, die geen enkele datacel beschrijft. Vaak staan er geen cellen onder een kolomkop of naast een rijkop, of is `<th>` alleen gebruikt om tekst vet te maken.

Schermlezers gebruiken kopcellen om gebruikers te vertellen in welke rij en kolom ze zijn. Een kop zonder iets om te labelen maakt de tabelstructuur verwarrend, en kan betekenen dat de echte relatie tussen koppen en gegevens niet goed in de opmaakcode staat.

## Wie het treft

- Gebruikers van een schermlezer, die cel voor cel door tabellen navigeren en op koppen vertrouwen.
- Gebruikers van een brailleleesregel, die één cel tegelijk lezen.
- Mensen die leesmodi of tools gebruiken die tabellen naar andere vormen omzetten.

## Hoe je het oplost

1. Zoek de gemelde kopcel op en bekijk de rij en kolom waar die bij hoort.
2. Ontbreken er gegevens, voeg dan de cellen toe die onder of naast de kop horen. Lege `<td>`-cellen zijn prima waar er geen waarde is.
3. Hoort de kop niet in de tabel, verwijder hem dan.
4. Is de cel geen kop maar alleen benadrukte tekst, verander haar dan in `<td>` en maak haar op met CSS.
5. Wordt de tabel alleen voor de lay-out gebruikt, verwijder dan alle `<th>`-elementen en geef haar `role="presentation"`, of gebruik liever CSS voor de lay-out.
6. Stel voor koppen die meerdere kolommen of rijen beslaan `colspan`, `rowspan` en `scope` in, zodat de browser kan bepalen welke cellen ze dekken.

De controle kan koppen vinden zonder bijbehorende datacellen. Een persoon moet nog beslissen of de tabelstructuur past bij wat de gegevens betekenen.

## Voorbeelden

```html incorrect
<table>
  <tr><th>Naam</th><th>Functie</th><th>Telefoon</th></tr>
  <tr><td>Ana Silva</td><td>Redacteur</td></tr>
  <tr><td>Ben Okafor</td><td>Ontwerper</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Naam</th><th>Functie</th></tr>
  <tr><td>Ana Silva</td><td>Redacteur</td></tr>
  <tr><td>Ben Okafor</td><td>Ontwerper</td></tr>
</table>
```
