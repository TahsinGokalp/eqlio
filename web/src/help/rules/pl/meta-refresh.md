---
title: Nie przeładowuj ani nie przekierowuj strony po upływie czasu
criteria: 2.2.1
---

## Co to oznacza

Strona ma element `<meta http-equiv="refresh">` z opóźnieniem. Po upływie tylu sekund przeglądarka przeładowuje stronę lub przenosi użytkownika pod inny adres, a użytkownik nie ma możliwości, aby to zatrzymać, spowolnić lub poprosić o więcej czasu.

Taka zmiana po upływie czasu może zabrać stronę w chwili, gdy ktoś jeszcze czyta lub wypełnia formularz. Traci on swoje miejsce na stronie, a wszystko, co wpisał, może zniknąć. Przekierowanie z zerowym opóźnieniem nie jest zgłaszane, ponieważ następuje, zanim użytkownik zacznie korzystać ze strony. Opóźnienia wynoszące 20 godzin lub więcej również są pomijane, ponieważ taki limit czasu jest na tyle długi, że nikomu nie przeszkadza.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy zostają przeniesieni na początek strony i muszą zacząć słuchać od nowa.
- Osoby czytające wolno lub potrzebujące więcej czasu, na przykład osoby z niepełnosprawnością poznawczą lub trudnościami w uczeniu się.
- Osoby z niepełnosprawnością ruchową, które mogą potrzebować więcej czasu, aby wypełnić formularz lub dotrzeć do łącza.
- Każdego, kto przerwał zadanie w połowie i po powrocie zastaje zmienioną stronę.

## Jak to naprawić

1. Usuń element `<meta http-equiv="refresh">`.
2. Jeśli strona została przeniesiona, użyj przekierowania po stronie serwera (odpowiedzi HTTP 301 lub 302) zamiast przekierowania po upływie czasu.
3. Jeśli treść wymaga aktualizacji, aktualizuj skryptem tylko zmienioną część i ogłaszaj zmianę w sposób nienachalny zamiast przeładowywać całą stronę.
4. Jeśli przeładowanie jest naprawdę potrzebne, daj użytkownikowi widoczną kontrolkę do przeładowania albo pozwól mu wyłączyć automatyczne odświeżanie, wydłużyć je lub ustawić dłuższy odstęp, zanim się zacznie.
5. Jeśli pokazujesz komunikat „Nastąpi przekierowanie”, podaj też łącze, za którym użytkownik może przejść, gdy będzie gotowy.

Kontrola sprawdza tylko element `<meta>`. Liczniki czasu uruchamiane przez skrypty nie są wykrywane, dlatego sprawdź je ręcznie.

## Przykłady

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Wyniki na żywo</title>
</head>
```

```html correct
<head>
  <title>Wyniki na żywo</title>
</head>
<body>
  <button type="button" id="refresh-scores">Odśwież wyniki</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Ta strona została przeniesiona. <a href="/new-location">Przejdź do nowej strony</a>.</p>
```
