---
title: Nadaj nazwę własnym przyciskom, łączom i pozycjom menu
criteria: 4.1.2
---

## Co to oznacza

Element z `role="button"`, `role="link"` lub `role="menuitem"` nie ma dostępnej nazwy. Są to własne kontrolki zbudowane z elementów takich jak `<div>` czy `<span>`. Ponieważ nie są natywnymi przyciskami ani łączami, nazwę otrzymują tylko z treści tekstowej, `aria-label`, `aria-labelledby` lub `title`, a tutaj żadne z nich nie daje niczego użytecznego.

Częstą przyczyną jest kontrolka zawierająca tylko ikonę: widoczną treścią jest SVG lub znak z fontu ikon, więc technologia wspomagająca nie ma tekstu do odczytania. Czytnik ekranu ogłasza wtedy tylko „przycisk” lub „łącze”, a użytkownik musi zgadywać, do czego służy.

Kontrola wykrywa kontrolkę bez nazwy. Nie oceni, czy znaleziona nazwa jest jasna i trafna, więc to nadal wymaga sprawdzenia przez człowieka.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą rolę bez żadnej wskazówki, co robi kontrolka.
- Użytkowników sterowania głosem, którzy nie mogą aktywować kontrolki, której nie potrafią nazwać.
- Osoby, które poruszają się po stronie za pomocą listy łączy i przycisków przeglądarki lub technologii wspomagającej.

## Jak to naprawić

1. Jeśli to możliwe, zastąp własną kontrolkę natywnym `<button>` lub `<a href>`. Mają one od razu obsługę klawiatury i właściwą rolę, choć nadal potrzebują nazwy.
2. Jeśli kontrolka ma widoczny tekst, upewnij się, że jest to prawdziwy tekst w elemencie, który nie jest ukryty przed technologią wspomagającą.
3. W kontrolce zawierającej tylko ikonę dodaj `aria-label` mówiący, co robi („Zamknij”, „Następna strona”), albo umieść w niej tekst ukryty wizualnie.
4. Jeśli widoczna etykieta już istnieje w innym miejscu, wskaż ją za pomocą `aria-labelledby`.
5. Oznacz samą ikonę dekoracyjną atrybutem `aria-hidden="true"`, aby nie wprowadzała szumu.
6. Jako nazwy użyj działania lub celu, a nie opisu ikony: „Szukaj”, a nie „Lupa”.

## Przykłady

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Zamknij">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Pomoc</span>
```
