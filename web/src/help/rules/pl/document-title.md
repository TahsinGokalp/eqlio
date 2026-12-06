---
title: Nadaj każdej stronie tytuł
criteria: 2.4.2
---

## Co to oznacza

Strona nie ma elementu `<title>` w `<head>` albo tytuł jest pusty. Tytuł to pierwsza rzecz, którą czytnik ekranu ogłasza po wczytaniu strony, i tekst wyświetlany na kartach przeglądarki, w historii, zakładkach i wynikach wyszukiwania.

Bez niego użytkownicy nie wiedzą, na jaką stronę trafili, ani nie potrafią odróżnić otwartych kart. Przeglądarki wyświetlają wtedy adres, który rzadko pomaga.

Automatyczna kontrola potwierdza, że istnieje niepusty tytuł. Nie oceni, czy tytuł opisuje stronę. Tytuł taki jak „Bez tytułu”, „Strona główna” na każdej stronie albo wszędzie ta sama nazwa witryny przechodzi kontrolę, ale nadal zmusza użytkowników do zgadywania. W aplikacjach jednostronicowych należy też sprawdzić, czy tytuł zmienia się wraz ze zmianą widoku.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą tytuł jako pierwszy i na jego podstawie upewniają się, gdzie są.
- Osoby z niepełnosprawnościami poznawczymi lub zaburzeniami pamięci, którym jasne tytuły pomagają orientować się w kartach i stronach.
- Osoby z wieloma otwartymi kartami, w tym użytkowników klawiatury i programów powiększających, którzy przełączają się między nimi według tytułu.

## Jak to naprawić

1. Dodaj jeden element `<title>` wewnątrz `<head>` na każdej stronie.
2. Najpierw opisz treść samej strony, potem podaj nazwę witryny: „Historia zamówień – Piekarnia Northwind”.
3. Zadbaj, aby każdy tytuł był unikalny w obrębie witryny, tak by strony dało się odróżnić w historii i zakładkach.
4. Uwzględnij ważny stan, gdy to pomaga, na przykład „Błąd: Zamówienie” po nieudanym wysłaniu formularza albo numer kroku w formularzu wieloetapowym.
5. W aplikacji jednostronicowej aktualizuj `document.title` przy każdej zmianie widoku.
6. Tytuły powinny być zwięzłe; karty i wyniki wyszukiwania skracają długie tytuły.

## Przykłady

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Historia zamówień – Piekarnia Northwind</title>
</head>
```
