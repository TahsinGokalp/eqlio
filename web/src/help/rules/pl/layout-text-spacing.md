---
title: Zachowaj czytelność tekstu przy większych odstępach
criteria: 1.4.12
---

## Co to oznacza

Niektórym osobom łatwiej się czyta przy większych odstępach między wierszami, akapitami, literami i słowami; ustawiają je za pomocą rozszerzenia przeglądarki lub własnego arkusza stylów. Strona nie może przy tym tracić treści: żaden tekst nie może zostać ucięty ani nachodzić na inny tekst.

Podczas skanowania prawdziwa przeglądarka stosuje do każdego elementu odstępy wymienione w kryterium sukcesu: wysokość wiersza 1,5 rozmiaru czcionki, odstęp po akapitach 2 rozmiary czcionki, odstęp między literami 0,12 i odstęp między słowami 0,16 rozmiaru czcionki. Kontrola porównuje tekst przed i po. Zgłasza błąd dla każdego pola z ukrytym nadmiarem, które teraz ucina tekst wcześniej pokazany w całości, zwykle pola o stałej wysokości lub szerokości.

Tekst skrócony wielokropkiem lub ograniczeniem liczby wierszy oraz tekst, który teraz nachodzi na inny tekst, pozostają do sprawdzenia: pełny tekst może być dostępny w innym miejscu, a nakładanie się może być zamierzone. Kontrola sprawdza stronę w stanie po wczytaniu; menu, okna dialogowe i podpowiedzi sprawdź ręcznie.

## Kogo to dotyczy

- Osoby z dysleksją lub słabowidzące, które potrzebują więcej miejsca, aby czytać.
- Osoby korzystające z własnych arkuszy stylów lub narzędzi do czytania.

## Jak to naprawić

1. Nie nadawaj polom zawierającym tekst stałej `height`; użyj `min-height` albo pozwól im rosnąć.
2. Unikaj `overflow: hidden` w polach z tekstem, chyba że tekst jest pokazany w całości w inny sposób.
3. Ustalaj rozmiar przycisków, kart i etykiet za pomocą dopełnienia (padding), a nie stałych szerokości i wysokości.
4. Zostaw miejsce na dłuższe wiersze w nawigacji i kartach, na przykład pozwalając elementom się zawijać.
5. Przetestuj stronę za pomocą bookmarkletu lub rozszerzenia zmieniającego odstępy w tekście i sprawdź, czy cały tekst pozostaje widoczny.

## Przykłady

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
