---
title: Używaj tylko istniejących nazw atrybutów ARIA
criteria: 4.1.2
---

## Co to oznacza

Element ma atrybut, który zaczyna się od `aria-`, ale nie jest zdefiniowany w specyfikacji ARIA. Przeglądarki przekazują dalej tylko znane sobie atrybuty, więc atrybut z literówką lub wymyślony jest po cichu ignorowany. Stan lub powiązanie, które miał opisywać, nigdy nie docierają do technologii wspomagającej.

Najczęściej są to literówki (`aria-lable`, `aria-labeledby` z jednym „l”), wymyślone nazwy kopiowane między projektami lub atrybuty ze starej wersji roboczej specyfikacji. Czasem biblioteka komponentów używa przedrostka `aria-` dla własnych ustawień, co daje ten sam efekt.

Automatyczna kontrola porównuje nazwę każdego atrybutu `aria-` z listą w specyfikacji. Nie wie, co autor chciał napisać, dlatego trzeba samodzielnie zdecydować, który prawdziwy atrybut, jeśli w ogóle, powinien go zastąpić.

## Kogo to dotyczy

- Użytkowników czytników ekranu, do których nie dociera nazwa, stan ani opis, które miał zapewnić atrybut.
- Użytkowników sterowania głosem, gdy uszkodzony atrybut miał nadać kontrolce nazwę.
- Programistów utrzymujących stronę, którzy mogą sądzić, że element jest dostępny, bo ma atrybut ARIA.

## Jak to naprawić

1. Przejrzyj każdy zgłoszony atrybut i znajdź poprawną nazwę. Częste poprawki to `aria-label`, `aria-labelledby` (dwa „l”), `aria-describedby` i `aria-expanded`.
2. Jeśli atrybut w ogóle nie jest przeznaczony dla technologii wspomagającej, zmień go na atrybut `data-`, na przykład `data-tooltip-position`.
3. Jeśli żaden prawdziwy atrybut nie odpowiada potrzebom, poszukaj natywnego elementu HTML lub innej roli ARIA, zamiast wymyślać atrybut.
4. Po zmianie nazwy sprawdź, czy wartość jest poprawna dla poprawionego atrybutu i czy atrybut jest dozwolony w roli elementu.
5. Zwracaj uwagę na ten problem w szablonach i współdzielonych komponentach, gdzie jedna literówka może się powtarzać na wielu stronach.

## Przykłady

```html incorrect
<input type="search" aria-lable="Szukaj produktów">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Zamknij okno dialogowe</span>
```

```html correct
<input type="search" aria-label="Szukaj produktów">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Zamknij okno dialogowe</span>
```
