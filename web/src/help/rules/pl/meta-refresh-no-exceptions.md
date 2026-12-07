---
title: W ogóle nie przeładowuj ani nie przekierowuj strony po upływie czasu
criteria: 2.2.4, 3.2.5
---

## Co to oznacza

Strona ma element `<meta http-equiv="refresh">` z opóźnieniem. Po upływie tylu sekund przeglądarka przeładowuje stronę lub przenosi użytkownika pod inny adres, choć użytkownik o to nie prosił.

Poziom A zgłasza już taki licznik czasu, gdy jest krótszy niż 20 godzin. Poziom AAA nie dopuszcza wyjątków: o przerwaniach musi decydować użytkownik (2.2.4 Przerywanie), a strona może się zmieniać tylko na jego żądanie (3.2.5 Zmiana na żądanie). Dlatego zgłaszane jest tu każde odświeżenie z opóźnieniem, niezależnie od jego długości. Przekierowanie z zerowym opóźnieniem nie jest zgłaszane, ponieważ następuje, zanim użytkownik zacznie korzystać ze strony.

To jest reguła poziomu AAA. WCAG nie zaleca wymagania poziomu AAA jako ogólnej zasady dla całych witryn, a wyniki tej reguły nie zmieniają oceny.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy zostają przeniesieni na początek strony i muszą zacząć słuchać od nowa.
- Osoby czytające wolno lub potrzebujące więcej czasu, na przykład osoby z niepełnosprawnością poznawczą lub trudnościami w uczeniu się.
- Osoby z niepełnosprawnością ruchową, które mogą potrzebować więcej czasu, aby wypełnić formularz lub dotrzeć do łącza.
- Każdego, kto przerwał zadanie w połowie i po powrocie zastaje zmienioną stronę.

## Jak to naprawić

1. Usuń element `<meta http-equiv="refresh">`.
2. Jeśli strona została przeniesiona, użyj przekierowania po stronie serwera (odpowiedzi HTTP 301 lub 302) zamiast przekierowania po upływie czasu.
3. Jeśli treść wymaga aktualizacji, daj użytkownikowi widoczną kontrolkę do jej zaktualizowania albo aktualizuj tylko zmienioną część, gdy użytkownik włączy automatyczne aktualizacje.

Kontrola sprawdza tylko element `<meta>`. Liczniki czasu uruchamiane przez skrypty nie są wykrywane, dlatego sprawdź je ręcznie.

## Przykłady

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Menu dnia</title>
</head>
```

```html correct
<head>
  <title>Menu dnia</title>
</head>
<body>
  <button type="button" id="refresh-menu">Pokaż najnowsze menu</button>
</body>
```
