---
title: Nadaj każdemu obrazowi alternatywę tekstową
criteria: 1.1.1
---

## Co to oznacza

Element `<img>` nie ma alternatywy tekstowej, którą mogłaby odczytać technologia wspomagająca: nie ma atrybutu `alt` ani `aria-label`, `aria-labelledby` czy `title`. Bez niej czytnik ekranu odczytuje nazwę pliku albo pomija obraz i zostawia lukę, której użytkownik nie widzi.

Każdy obraz wymaga decyzji. Jeśli niesie informację, alternatywa mówi, jaka to informacja. Jeśli jest tylko dekoracją, pusty `alt=""` informuje technologię wspomagającą, że należy go pominąć.

## Kogo to dotyczy

- Osoby niewidome i słabowidzące, które korzystają z czytnika ekranu lub monitora brajlowskiego.
- Osoby przeglądające strony z wyłączonymi obrazami albo przy wolnym połączeniu, gdy obrazy się nie wczytują.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, gdy obraz jest łączem lub przyciskiem.

## Jak to naprawić

1. Dodaj atrybut `alt` do każdego elementu `<img>`.
2. Dla obrazu informacyjnego opisz krótko jego cel, a nie wygląd: „Logo firmy” jest mniej przydatne niż nazwa firmy.
3. Dla obrazu w łączu lub przycisku bez innego tekstu opisz, dokąd prowadzi łącze lub co robi przycisk.
4. Dla obrazu czysto dekoracyjnego użyj `alt=""` (bez spacji między cudzysłowami) albo przenieś go do CSS.
5. Nie zaczynaj od „Obraz przedstawiający” czy „Zdjęcie”; czytniki ekranu same ogłaszają, że to obraz.
6. Jeśli wykres lub diagram wymaga więcej niż jednego zdania, zachowaj krótki `alt`, a pełny opis podaj w tekście obok.

## Przykłady

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Piekarnia Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Koszyk"></a>
<img src="/images/divider.png" alt="">
```
