---
title: Podaj język strony w elemencie html
criteria: 3.1.1
---

## Co to oznacza

Element `<html>` nie ma atrybutu `lang` albo jest on pusty. Bez niego przeglądarki i technologia wspomagająca muszą zgadywać, w jakim języku napisana jest strona. Czytniki ekranu zwykle używają wtedy domyślnego głosu użytkownika, więc strona po niemiecku może zostać odczytana z angielską wymową i stać się trudna lub niemożliwa do zrozumienia.

Ustawienie języka wpływa też na inne rzeczy: jakie słowniki dzielenia wyrazów i sprawdzania pisowni są stosowane, jak narzędzia do tłumaczenia traktują stronę i jakie glify czcionki są wybierane dla niektórych pism.

Kontrola potwierdza jedynie, że wartość `lang` istnieje. Nie oceni, czy wartość odpowiada językowi, w którym tekst jest faktycznie napisany; powinna to potwierdzić osoba znająca treść.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy potrzebują właściwego głosu i zasad wymowy, aby zrozumieć tekst.
- Osoby korzystające z syntezy mowy lub narzędzi do czytania na głos jako wsparcia w czytaniu, w tym wiele osób z dysleksją.
- Osoby korzystające z automatycznego tłumaczenia, które działa lepiej, gdy język źródłowy jest znany.
- Użytkowników monitorów brajlowskich, ponieważ tabele brajlowskie zależą od języka.

## Jak to naprawić

1. Dodaj do elementu `<html>` atrybut `lang` z głównym językiem strony, na przykład `lang="pl"`, `lang="en"` lub `lang="de"`.
2. Użyj poprawnego znacznika języka. Podznacznik regionu jest opcjonalny (`en-GB`, `pt-BR`); dodawaj go tylko wtedy, gdy wariant regionalny ma znaczenie.
3. W witrynie obsługującej kilka języków ustawiaj wartość dla każdej strony z tego samego źródła, które wybiera język treści, aby nigdy nie przestała się z nim zgadzać.
4. Dla fragmentów w innym języku wewnątrz strony dodaj `lang` do obejmującego je elementu, na przykład `<blockquote lang="fr">`.
5. Upewnij się, że aplikacje jednostronicowe aktualizują atrybut, gdy użytkownik zmienia język bez przeładowania strony.

## Przykłady

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="en">
  <head><title>Opening hours</title></head>
  <body>...</body>
</html>
```
