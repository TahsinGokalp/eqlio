---
title: Nadaj osadzonym obiektom alternatywę tekstową
criteria: 1.1.1
---

## Co to oznacza

Element `<object>` nie ma alternatywy tekstowej. Nie ma `aria-label`, `aria-labelledby` ani `title`, a między jego znacznikami nie ma czytelnej treści zastępczej. Czytnik ekranu może jedynie powiedzieć, że coś jest osadzone, ale nie co to jest.

Element `<object>` służy do osadzania na przykład plików PDF, obrazów, plików SVG lub starszych treści z wtyczek. Cokolwiek pokazuje, osoby, które tego nie widzą, albo których przeglądarka nie potrafi tego wyświetlić, muszą wiedzieć, co zawiera i jak inaczej do tego dotrzeć.

## Kogo to dotyczy

- Osoby niewidome i słabowidzące, które korzystają z czytnika ekranu lub monitora brajlowskiego.
- Osoby, których przeglądarka lub urządzenie nie potrafi wyświetlić osadzonej treści.
- Użytkowników sterowania głosem, którzy potrzebują nazwy, aby wskazać treść.

## Jak to naprawić

1. Nadaj elementowi `<object>` krótką nazwę za pomocą `aria-label` albo wskaż widoczny nagłówek lub podpis za pomocą `aria-labelledby`.
2. Umieść między znacznikiem otwierającym a zamykającym treść rezerwową, na przykład zdanie opisujące zawartość i łącze do jej pobrania. Przeglądarki pokazują ją, gdy nie mogą wyświetlić obiektu.
3. Do osadzonego dokumentu podaj też bezpośrednie łącze, aby można go było otworzyć w odpowiednim narzędziu.
4. Jeśli obiekt jest czysto dekoracyjny, nadaj mu `role="presentation"` lub `role="none"`, aby był pomijany; zdarza się to rzadko.
5. Gdy to możliwe, użyj zamiast tego bardziej odpowiedniego elementu: `<img>` z `alt` dla obrazów, `<video>` dla wideo.

Kontrola może stwierdzić, że nazwa lub tekst rezerwowy istnieje. Czy naprawdę opisuje treść, musi ocenić człowiek.

## Przykłady

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Raport roczny 2025">
  <p>Przeglądarka nie może wyświetlić tego pliku PDF.
    <a href="/reports/annual-2025.pdf">Pobierz raport roczny 2025 (PDF, 2 MB)</a>.</p>
</object>
```
