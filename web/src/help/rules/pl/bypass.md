---
title: Zapewnij możliwość pominięcia powtarzającej się treści
criteria: 2.4.1
---

## Co to oznacza

Strona nie daje możliwości przeskoczenia bloków, które powtarzają się na każdej stronie, takich jak nagłówek witryny i główna nawigacja. Kontrola szuka co najmniej jednego z następujących elementów: punktu orientacyjnego `<main>` (lub `role="main"`), łącza pomijającego, które wskazuje główną treść, albo nagłówków oznaczających początek sekcji. Nie znalazła żadnego z nich.

Bez nich użytkownik klawiatury musi na każdej stronie przejść klawiszem Tab przez wszystkie pozycje menu, zanim dotrze do treści, a użytkownik czytnika ekranu nie ma szybkiego sposobu, aby przeskoczyć do miejsca, w którym strona naprawdę się zaczyna.

Automatyczna kontrola może jedynie potwierdzić, że jeden z tych mechanizmów istnieje. Nie oceni, czy łącze pomijające rzeczywiście działa, czy element `<main>` obejmuje właściwą treść ani czy nagłówki są rozmieszczone sensownie. Należy to przetestować ręcznie.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy na każdej stronie mogą potrzebować dziesiątek naciśnięć klawiszy, aby minąć nawigację.
- Użytkowników czytników ekranu, którzy poruszają się po stronie za pomocą punktów orientacyjnych i nagłówków.
- Osoby z niepełnosprawnościami ruchowymi korzystające z przełączników lub innych powolnych metod wprowadzania, dla których każdy dodatkowy krok jest kosztowny.

## Jak to naprawić

1. Umieść główną treść każdej strony w jednym elemencie `<main>`.
2. Dla pozostałych obszarów używaj `<header>`, `<nav>` i `<footer>`, aby technologia wspomagająca mogła wyświetlić je jako punkty orientacyjne.
3. Dodaj łącze „Przejdź do głównej treści” jako pierwszy element przyjmujący fokus. Może być ukryte, dopóki nie otrzyma fokusu, ale wtedy musi stać się widoczne.
4. Skieruj łącze pomijające na `id` głównej treści i sprawdź, czy po jego użyciu fokus rzeczywiście się tam przenosi.
5. Nadaj głównej treści nagłówek, zwykle `<h1>`, aby działała też nawigacja po nagłówkach.

## Przykłady

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Historia zamówień</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Przejdź do głównej treści</a>
  <header><nav aria-label="Główna">...</nav></header>
  <main id="main"><h1>Historia zamówień</h1>...</main>
</body>
```
