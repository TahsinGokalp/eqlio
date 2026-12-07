---
title: Używaj jednego elementu label na pole formularza
criteria: 3.3.2
---

## Co to oznacza

Pole formularza jest powiązane z więcej niż jednym elementem `<label>`, albo przez kilka elementów `<label for>` z tym samym celem, albo przez połączenie obejmującego `<label>` i `<label for>`. Przeglądarki i technologie wspomagające obsługują to niespójnie: niektóre odczytują wszystkie etykiety, inne tylko pierwszą, a jeszcze inne tylko ostatnią. Użytkownicy mogą usłyszeć niepełną lub mylącą nazwę pola.

Często dzieje się tak, gdy wskazówka lub komunikat o błędzie są zapisane jako drugi `<label>` albo gdy projekt powtarza etykietę dla małych ekranów.

Automatyczna kontrola liczy etykiety wskazujące pole. Nie oceni, która z nich zawiera prawdziwą nazwę ani czy dodatkowy tekst jest wskazówką, która powinna znaleźć się gdzie indziej; należy to ustalić na podstawie treści.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć tylko część etykiety albo wskazówkę tam, gdzie oczekują nazwy pola.
- Użytkowników sterowania głosem, którzy mogą nie wiedzieć, który tekst etykiety wypowiedzieć, aby dotrzeć do pola.
- Osoby z niepełnosprawnościami poznawczymi, którym pomaga jedna jasna, spójna etykieta przy każdym polu.

## Jak to naprawić

1. Zachowaj dla każdego pola jeden `<label>` zawierający nazwę pola.
2. Teksty wskazówek, przykłady formatu i komunikaty o błędach zamień na zwykłe elementy, takie jak `<span>` lub `<p>`, i powiąż je z polem za pomocą `aria-describedby`.
3. Jeśli etykieta naprawdę musi łączyć kilka fragmentów widocznego tekstu, użyj `aria-labelledby` z listą wartości `id` zamiast dodatkowych elementów `<label>`.
4. Nie łącz obejmującego `<label>` z osobnym `<label for>` dla tego samego pola.
5. Jeśli istnieje zduplikowana etykieta dla innego rozmiaru ekranu, pokazuj lub ukrywaj jeden element za pomocą CSS zamiast mieć dwa.

## Przykłady

```html incorrect
<label for="dob">Data urodzenia</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Użyj formatu DD.MM.RRRR</label>
```

```html correct
<label for="dob">Data urodzenia</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Użyj formatu DD.MM.RRRR</p>
```
