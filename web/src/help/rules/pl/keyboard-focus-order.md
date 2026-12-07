---
title: Spraw, aby kolejność tabulacji odpowiadała kolejności wizualnej
criteria: 2.4.3
---

## Co to oznacza

Gdy ktoś naciska klawisz Tab, fokus powinien przechodzić przez stronę w kolejności zgodnej z jej znaczeniem, zwykle w kolejności czytania treści. Jeśli fokus przeskakuje w różne miejsca, użytkownik gubi się i może pominąć części strony.

Podczas skanowania prawdziwa przeglądarka przechodzi przez stronę klawiszem Tab. Kontrola nigdy nie zgłasza błędu, tylko elementy do sprawdzenia: gdy fokus wraca w górę strony o więcej niż połowę wysokości ekranu oraz gdy element ma dodatni `tabindex`. Przy ocenie przeskoków pomijane są przystanki w elementach o stałym lub przyklejonym położeniu, takich jak przypięty nagłówek.

Nie każdy przeskok jest problemem: fokus może słusznie wrócić w górę do paska bocznego albo do następnej kolumny układu. Człowiek musi ocenić, czy kolejność nadal ma sens, dlatego przejdź samodzielnie klawiszem Tab przez zgłoszone miejsca.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy oczekują, że fokus będzie się przesuwał w kolejności czytania.
- Użytkowników programów powiększających, którzy widzą tylko część ekranu i gubią się, gdy fokus przeskakuje.
- Użytkowników czytników ekranu, dla których kolejność w kodzie decyduje o kolejności odczytywania strony.
- Osoby z trudnościami z uwagą lub pamięcią.

## Jak to naprawić

1. Umieść elementy w kodzie w tej samej kolejności, w jakiej pojawiają się na ekranie.
2. Nie używaj dodatniego `tabindex` (na przykład `tabindex="1"`). Użyj `tabindex="0"` albo w ogóle nie używaj `tabindex`, a zamiast tego zmień kolejność w kodzie.
3. Unikaj CSS, który zmienia kolejność wizualną w sposób zmieniający znaczenie, na przykład `order`, `flex-direction: row-reverse` lub pozycjonowania bezwzględnego.
4. Przejdź przez stronę klawiszem Tab i sprawdź, czy kolejność ma sens.

## Przykłady

```html incorrect
<form>
  <label for="name">Imię i nazwisko</label>
  <input id="name" tabindex="2">
  <label for="email">E-mail</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Wyślij</button>
</form>
```

```html correct
<form>
  <label for="name">Imię i nazwisko</label>
  <input id="name">
  <label for="email">E-mail</label>
  <input id="email">
  <button>Wyślij</button>
</form>
```
