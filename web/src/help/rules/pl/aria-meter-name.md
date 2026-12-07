---
title: Nadaj nazwę każdemu licznikowi
criteria: 1.1.1
---

## Co to oznacza

Element z `role="meter"` nie ma dostępnej nazwy. Licznik pokazuje pomiar w znanym zakresie, na przykład zajętość dysku, poziom baterii lub siłę hasła. Wizualnie wszystko mówią pasek i jego kolor, ale technologia wspomagająca może przekazać tylko liczbę, więc bez nazwy czytnik ekranu powie coś w rodzaju „licznik, 70 procent”, bez żadnej wskazówki, co jest mierzone.

Gdy na stronie jest kilka liczników, problem rośnie: użytkownik słyszy kilka liczb i nie potrafi ich od siebie odróżnić.

Kontrola wykrywa liczniki zupełnie pozbawione nazwy. Nie oceni, czy dodana nazwa dobrze wyjaśnia pomiar ani czy sama wartość jest przekazywana w użyteczny sposób.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą wartość, nie wiedząc, czego dotyczy.
- Użytkowników monitorów brajlowskich, do których dociera ta sama goła liczba.
- Osoby z niepełnosprawnościami poznawczymi, które korzystają z narzędzi do czytania, aby zrozumieć grafikę na ekranie.

## Jak to naprawić

1. Jeśli licznik ma widoczną etykietę, nadaj etykiecie `id` i wskaż ją w liczniku za pomocą `aria-labelledby`.
2. Jeśli nie ma widocznej etykiety, dodaj `aria-label` nazywający pomiar, na przykład „Zajęte miejsce”.
3. Rozważ użycie zamiast tego natywnego elementu `<meter>` z etykietą `<label for>`.
4. Jeśli sama liczba nie ma znaczenia, dodaj `aria-valuetext` z czytelną wersją, na przykład „7 z 10 GB”.
5. Nie używaj licznika do pokazywania postępu zadania; do tego służy `progressbar`.

## Przykłady

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Zajęte miejsce</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 z 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
