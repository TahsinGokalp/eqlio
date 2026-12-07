---
title: Umieszczaj elementy listy wewnątrz listy
criteria: 1.3.1
---

## Co to oznacza

Element `<li>` nie znajduje się wewnątrz elementu `<ul>`, `<ol>` ani `<menu>` (ani elementu z `role="list"`). Element listy ma znaczenie tylko jako część listy. Samodzielnie przeglądarki mogą nadal rysować punktor, ale technologia wspomagająca nie wie, do której listy należy, ile jest elementów ani gdzie lista się zaczyna i kończy.

Często dzieje się tak, gdy elementy listy są rozdzielone między komponenty, gdy opakowujący `<div>` zastępuje element listy albo gdy rola listy nadrzędnej zostaje zmieniona za pomocą ARIA, na przykład `<ul role="navigation">`.

Kontrola sprawdza element nadrzędny. Nie oceni, czy zbiór elementów jest pogrupowany tak, jak sugeruje projekt wizualny, dlatego człowiek powinien sprawdzić, jak elementy są prezentowane.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy w przeciwnym razie usłyszeliby „lista, 4 elementy” i mogliby przechodzić od elementu do elementu.
- Użytkowników monitorów brajlowskich, których wynik zależy od struktury listy.
- Osoby korzystające z trybów czytania lub własnych arkuszy stylów, które polegają na poprawnym kodzie przy układaniu treści.

## Jak to naprawić

1. Umieść elementy `<li>` w elemencie `<ul>` (dla elementów bez określonej kolejności) lub `<ol>` (gdy kolejność ma znaczenie).
2. Jeśli komponent renderuje pojedyncze elementy `<li>`, upewnij się, że komponent nadrzędny renderuje wokół nich element listy.
3. Nie nadpisuj roli listy nadrzędnej. Jeśli potrzebujesz punktu orientacyjnego nawigacji, umieść listę w elemencie `<nav>` zamiast nadawać liście `role="navigation"`.
4. Jeśli element w ogóle nie jest częścią listy, zastąp `<li>` bardziej odpowiednim elementem, takim jak `<p>` lub `<div>`.
5. Jeśli usuwasz punktory za pomocą CSS, zachowaj kod listy; niektóre przeglądarki porzucają semantykę listy, gdy ustawiono `list-style: none`, więc pomóc może dodanie `role="list"` do `<ul>`.

## Przykłady

```html incorrect
<div class="menu">
  <li><a href="/">Strona główna</a></li>
  <li><a href="/contact">Kontakt</a></li>
</div>
```

```html correct
<nav aria-label="Główna">
  <ul class="menu">
    <li><a href="/">Strona główna</a></li>
    <li><a href="/contact">Kontakt</a></li>
  </ul>
</nav>
```
