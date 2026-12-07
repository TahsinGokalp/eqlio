---
title: Kieruj atrybuty headers na komórki nagłówka w tej samej tabeli
criteria: 1.3.1
---

## Co to oznacza

Komórka tabeli ma atrybut `headers`, ale co najmniej jedna z zawartych w nim wartości `id` nie odpowiada komórce w tej samej tabeli. Wartość `id` może być błędnie zapisana, należeć do komórki w innej tabeli, w ogóle nie istnieć albo wskazywać samą komórkę.

Atrybut `headers` wymienia komórki nagłówka opisujące komórkę danych, aby czytnik ekranu mógł je ogłaszać, gdy użytkownik porusza się po tabeli. Gdy powiązanie jest zerwane, użytkownik słyszy niewłaściwe nagłówki albo żadne i traci orientację, co oznacza dana wartość.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy polegają na ogłaszanych nagłówkach, aby zrozumieć każdą wartość.
- Użytkowników monitorów brajlowskich, którzy czytają po jednej komórce.
- Osoby korzystające z narzędzi przekształcających tabele do innych formatów, takich jak tryby czytania.

## Jak to naprawić

1. Dla każdej wartości `id` w atrybucie `headers` sprawdź, czy w tej samej tabeli istnieje komórka nagłówka z dokładnie takim `id`. Wielkość liter ma znaczenie, a wartości są oddzielone spacjami.
2. Popraw błędnie zapisane wartości i usuń te, które już nie istnieją.
3. Upewnij się, że komórka nie wymienia własnego `id`.
4. Nadaj każdej komórce nagłówka unikalne `id` i używaj dla tych komórek `<th>`.
5. W prostej tabeli z jednym wierszem nagłówków kolumn i ewentualnie jedną kolumną nagłówków wierszy zwykle można usunąć `headers` i oprzeć się na `<th>` z `scope`.

Kontrola potwierdza, że odwołania wskazują istniejące komórki. Nie oceni, czy wybrane nagłówki są właściwe dla każdej komórki, dlatego przeczytaj tabelę czytnikiem ekranu albo sprawdź powiązania ręcznie.

## Przykłady

```html incorrect
<table>
  <tr><th id="item">Produkt</th><th id="price">Cena</th></tr>
  <tr><td headers="itme">Herbata</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Produkt</th><th id="price">Cena</th></tr>
  <tr><td headers="item">Herbata</td><td headers="price">3,50</td></tr>
</table>
```
