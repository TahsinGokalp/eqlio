---
title: Upewnij się, że każdy nagłówek tabeli opisuje jakieś dane
criteria: 1.3.1
---

## Co to oznacza

Tabela danych ma komórkę nagłówka, oznaczoną elementem `<th>` lub rolą nagłówka, która nie opisuje żadnych komórek danych. Często nagłówek kolumny nie ma pod sobą komórek, nagłówek wiersza nie ma obok siebie komórek albo `<th>` użyto tylko po to, aby pogrubić tekst.

Czytniki ekranu używają komórek nagłówka, aby mówić użytkownikom, w którym wierszu i w której kolumnie się znajdują. Nagłówek, który nie ma czego opisywać, sprawia, że struktura tabeli jest myląca, i może oznaczać, że rzeczywiste powiązanie między nagłówkami a danymi nie jest poprawnie oznaczone w kodzie.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy poruszają się po tabelach komórka po komórce i polegają na nagłówkach.
- Użytkowników monitorów brajlowskich, którzy czytają po jednej komórce.
- Osoby korzystające z trybów czytania lub narzędzi przekształcających tabele do innych formatów.

## Jak to naprawić

1. Znajdź zgłoszoną komórkę nagłówka i sprawdź wiersz i kolumnę, do których należy.
2. Jeśli brakuje danych, dodaj komórki, które należą pod nagłówkiem lub obok niego. Puste komórki `<td>` są w porządku tam, gdzie nie ma wartości.
3. Jeśli nagłówek nie należy do tabeli, usuń go.
4. Jeśli komórka nie jest nagłówkiem, a tylko wyróżnionym tekstem, zmień ją na `<td>` i nadaj jej styl za pomocą CSS.
5. Jeśli tabela służy tylko do układu strony, usuń wszystkie elementy `<th>` i nadaj jej `role="presentation"` albo, co lepsze, użyj CSS do układu.
6. Dla nagłówków obejmujących kilka kolumn lub wierszy ustaw `colspan`, `rowspan` i `scope`, aby przeglądarka mogła ustalić, które komórki obejmują.

Kontrola może znaleźć nagłówki bez odpowiadających im komórek danych. Człowiek musi jednak zdecydować, czy struktura tabeli odpowiada znaczeniu danych.

## Przykłady

```html incorrect
<table>
  <tr><th>Imię i nazwisko</th><th>Funkcja</th><th>Telefon</th></tr>
  <tr><td>Ana Silva</td><td>Redaktorka</td></tr>
  <tr><td>Ben Okafor</td><td>Projektant</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Imię i nazwisko</th><th>Funkcja</th></tr>
  <tr><td>Ana Silva</td><td>Redaktorka</td></tr>
  <tr><td>Ben Okafor</td><td>Projektant</td></tr>
</table>
```
