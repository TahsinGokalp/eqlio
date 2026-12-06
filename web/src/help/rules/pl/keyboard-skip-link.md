---
title: Zacznij stronę od działającego łącza pomijającego
criteria: 2.4.1
---

## Co to oznacza

Łącze pomijające pozwala użytkownikom klawiatury przeskoczyć nagłówek i nawigację powtarzające się na każdej stronie i przejść od razu do głównej treści. Zwykle jest to pierwsze łącze na stronie, ukryte do chwili otrzymania fokusu.

Podczas skanowania prawdziwa przeglądarka przechodzi przez stronę klawiszem Tab. Kontrola zgłasza błąd, gdy jeden z pierwszych trzech przystanków tabulacji jest łączem do miejsca na tej samej stronie, ale jego cel nie istnieje albo przejście za nim nie przenosi tam fokusu. Zgłasza stronę do sprawdzenia, gdy wśród pierwszych przystanków nie ma takiego łącza, a przed główną treścią jest co najmniej pięć przystanków albo dziesięć na stronie bez punktu orientacyjnego `<main>`.

Strona bez łącza pomijającego może nadal pozwalać na pominięcie powtarzających się bloków dzięki punktom orientacyjnym i nagłówkom, między którymi przeskakują użytkownicy czytników ekranu. Kontrola nie oceni, czy to wystarczy, dlatego o stronach zgłoszonych do sprawdzenia decyduje człowiek.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy w przeciwnym razie na każdej stronie przechodzą klawiszem Tab przez całą nawigację.
- Osoby korzystające z przełączników lub innych powolnych metod wprowadzania, dla których każdy dodatkowy krok jest kosztowny.
- Użytkowników programów powiększających, którzy mogą nie widzieć, gdzie zaczyna się główna treść.

## Jak to naprawić

1. Uczyń łącze „Przejdź do głównej treści” pierwszym elementem przyjmującym fokus na stronie.
2. Skieruj je na `id` głównej treści, na przykład `href="#main"` i `<main id="main">`.
3. Jeśli przejście za łączem nie przenosi fokusu w każdej przeglądarce, dodaj do celu `tabindex="-1"`.
4. Łącze może być ukryte do chwili otrzymania fokusu, ale wtedy musi stać się widoczne.
5. Przejdź za łączem za pomocą klawiatury i sprawdź, czy kolejne naciśnięcie klawisza Tab prowadzi do pierwszego elementu w głównej treści.

## Przykłady

```html incorrect
<a href="#content" class="skip-link">Przejdź do głównej treści</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Przejdź do głównej treści</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
