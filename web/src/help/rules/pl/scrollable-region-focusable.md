---
title: Spraw, aby przewijane obszary były dostępne z klawiatury
criteria: 2.1.1, 2.1.3
---

## Co to oznacza

Element na stronie ma własny pasek przewijania, ponieważ jego treść jest większa niż pole, a jego `overflow` ma wartość `auto` lub `scroll`. Jednak ani sam element, ani nic w jego wnętrzu nie może przyjąć fokusu klawiatury.

Użytkownicy myszy i ekranów dotykowych mogą przewijać obszar, ale użytkownicy klawiatury nie mogą przenieść do niego fokusu, więc klawisze strzałek i Page Down przewijają zamiast tego całą stronę. Uciętej treści nie da się wtedy nigdy przeczytać. Niektóre przeglądarki same sprawiają już, że takie obszary przyjmują fokus, ale nie wszystkie, więc strona nie powinna na tym polegać.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy nie mogą przewinąć obszaru, aby zobaczyć ukrytą treść.
- Osoby z niepełnosprawnością ruchową korzystające z przełączników lub innych urządzeń wejściowych działających jak klawiatura.
- Użytkowników czytników ekranu, którzy mogą nie wiedzieć, że obszar się przewija, ani co zawiera.

## Jak to naprawić

1. Dodaj `tabindex="0"` do przewijanego elementu, aby użytkownicy klawiatury mogli przenieść do niego fokus i przewijać go klawiszami strzałek.
2. Nadaj mu nazwę i rolę, aby czytniki ekranu ogłaszały, czym jest, na przykład `role="region"` z `aria-label` lub `aria-labelledby` wskazującym jego nagłówek.
3. Upewnij się, że obrys fokusu jest na tym elemencie wyraźnie widoczny.
4. Jeśli obszar zawiera łącza lub pola formularza, sprawdź, czy przeniesienie do nich fokusu przewija także ukrytą część do widoku; jeśli w ten sposób można dotrzeć do całej treści, dodatkowy przystanek tabulacji nie jest potrzebny.
5. Zastanów się, czy wewnętrzne przewijanie jest w ogóle potrzebne. Pozwolenie treści rosnąć razem ze stroną jest często prostsze dla wszystkich.

Kontrola wykrywa przewijane obszary bez elementu przyjmującego fokus. Nie oceni, czy da się dotrzeć do każdej części treści, dlatego przetestuj obszar za pomocą klawiatury.

## Przykłady

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Regulamin …</p>
  <p>Więcej tekstu, który się nie mieści …</p>
</div>
```

```html correct
<h2 id="terms-heading">Regulamin</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Regulamin …</p>
  <p>Więcej tekstu, który się nie mieści …</p>
</div>
```
