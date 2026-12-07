---
title: Pozwól użytkownikom zmieniać odstępy w tekście ustawione w stylach wbudowanych
criteria: 1.4.12
---

## Co to oznacza

Element ustawia `line-height`, `letter-spacing` lub `word-spacing` w atrybucie `style` i oznacza je jako `!important`. Style wbudowane oznaczone jako ważne mają pierwszeństwo przed niemal każdym arkuszem stylów użytkownika, rozszerzeniem przeglądarki czy narzędziem do czytania, więc osoby, które do wygodnego czytania potrzebują większych odstępów, nie mogą ich zmienić w tym tekście.

WCAG oczekuje, że można zwiększyć wysokość linii do 1,5 rozmiaru czcionki, odstępy między akapitami do 2-krotności, odstępy między literami do 0,12 i odstępy między wyrazami do 0,16 rozmiaru czcionki bez utraty treści lub funkcjonalności. Jest to możliwe tylko wtedy, gdy strona nie blokuje tych wartości.

Automatyczna kontrola sprawdza tylko wbudowane atrybuty `style`. Nie widzi reguł `!important` w arkuszach stylów i nie sprawdza, czy po zwiększeniu odstępów tekst nachodzi na siebie lub jest obcinany. Aby sprawdzić całą stronę, należy użyć skryptozakładki (bookmarkletu) do odstępów w tekście lub arkusza stylów użytkownika.

## Kogo to dotyczy

- Osoby z dysleksją, którym często łatwiej czytać przy większych odstępach między literami, wyrazami i liniami.
- Osoby słabowidzące, które mogą łączyć większe odstępy z powiększeniem.
- Osoby z niepełnosprawnościami poznawczymi, którym pomaga mniej zagęszczony tekst.

## Jak to naprawić

1. Usuń `!important` z wbudowanych deklaracji `line-height`, `letter-spacing` i `word-spacing`.
2. Jeszcze lepiej przenieś odstępy do arkusza stylów, gdzie łatwiej nimi zarządzać i je nadpisywać.
3. Unikaj stałych wysokości kontenerów z tekstem, aby wiersze mogły się zawijać, a pole mogło rosnąć, gdy odstępy się zwiększają.
4. Unikaj `overflow: hidden` w polach tekstowych, chyba że treść na pewno się zmieści przy większych odstępach.
5. Przetestuj stronę z zastosowanymi powyższymi wartościami odstępów i sprawdź, czy żaden tekst nie jest obcięty, nie nachodzi na inny ani nie jest ukryty.

## Przykłady

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  Dostawa trwa od trzech do pięciu dni roboczych.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  Dostawa trwa od trzech do pięciu dni roboczych.
</p>
```
