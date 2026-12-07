---
title: Nadaj każdej karcie dostępną nazwę
criteria: 4.1.2
---

## Co to oznacza

Element z `role="tab"` nie ma dostępnej nazwy. Karta to kontrolka, za pomocą której przełącza się panele w zestawie kart, więc gdy nie ma nazwy, czytnik ekranu ogłasza tylko „karta, 2 z 4”, a użytkownik musi zgadywać, co otwiera każda z nich.

Zwykle dzieje się tak, gdy karta pokazuje tylko ikonę, gdy jej tekst jest ukryty przed technologią wspomagającą lub gdy `aria-labelledby` wskazuje `id`, którego nie ma na stronie.

Automatyczna kontrola wykrywa brak nazwy. Nie oceni, czy znaleziona nazwa jest jasna, dlatego należy sprawdzić, czy nazwa każdej karty odpowiada nagłówkowi lub treści panelu, którym steruje.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą każdą kartę bez etykiety i nie potrafią odróżnić paneli.
- Użytkowników sterowania głosem, którzy potrzebują widocznej nazwy do wypowiedzenia, aby przełączać karty.
- Użytkowników monitorów brajlowskich, którzy otrzymują ten sam pusty komunikat w postaci tekstu.

## Jak to naprawić

1. Umieść widoczny tekst w każdym elemencie z `role="tab"`. To najprostsze i najbardziej niezawodne rozwiązanie, które pomaga też osobom widzącym.
2. Jeśli karta pokazuje tylko ikonę, dodaj `aria-label` z krótką nazwą albo umieść w karcie tekst ukryty wizualnie. Samą ikonę oznacz `aria-hidden="true"`, aby nie była odczytywana dwukrotnie.
3. Jeśli używasz `aria-labelledby`, upewnij się, że każde wymienione w nim `id` istnieje i zawiera tekst.
4. Nazwy kart powinny być krótkie i różne. Dwie karty „Szczegóły” w jednym zestawie są równie mylące jak brak nazw.
5. Zadbaj, aby widoczny tekst i dostępna nazwa były zgodne albo przynajmniej aby nazwa zaczynała się od widocznych słów, tak by użytkownicy sterowania głosem mogli wypowiedzieć to, co widzą.
6. Przy okazji sprawdź resztę wzorca kart: karty znajdują się w elemencie z `role="tablist"`, a każda karta wskazuje swój panel za pomocą `aria-controls`.

## Przykłady

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Przegląd"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Ustawienia</button>
</div>
```
