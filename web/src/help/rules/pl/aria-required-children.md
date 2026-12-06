---
title: Umieszczaj właściwe pozycje w widżetach złożonych i listach
criteria: 1.3.1
---

## Co to oznacza

Element ma `role`, która oczekuje określonych ról elementów podrzędnych, ale jego zawartość do nich nie pasuje. Niektóre role mają sens tylko jako kontenery na konkretne pozycje: `list` zawiera elementy `listitem`, `listbox` zawiera elementy `option`, `tablist` zawiera elementy `tab`, `menu` zawiera pozycje menu, `tree` zawiera elementy `treeitem`, a `table` lub `grid` zawiera wiersze. Tutaj w kontenerze brakuje oczekiwanych pozycji albo bezpośrednio w nim znajdują się elementy o innych rolach.

Technologia wspomagająca korzysta z tej struktury, aby podać liczbę pozycji, wskazać wybraną i umożliwić przechodzenie między nimi. Gdy struktura jest uszkodzona, czytnik ekranu może ogłosić „lista, 0 pozycji” albo w ogóle nie znaleźć opcji, a oczekiwana obsługa klawiatury może nie działać.

Kontrola sprawdza role w kodzie. Nie oceni, czy pozycje dodane później przez skrypt poprawnie wypełnią kontener, dlatego należy przetestować widżet w każdym stanie.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy tracą informacje o liczbie pozycji, ich położeniu i wyborze.
- Użytkowników monitorów brajlowskich, z tego samego powodu.
- Użytkowników klawiatury korzystających z technologii wspomagającej, która opiera się na tej strukturze przy przechodzeniu między pozycjami.

## Jak to naprawić

1. Sprawdź, jakich ról elementów podrzędnych wymaga rola kontenera, i nadaj tę rolę każdej pozycji, na przykład `role="option"` wewnątrz `listbox`.
2. Usuń każdy element między kontenerem a jego pozycjami, który dodaje własną rolę. Częsty przypadek to `<li>` wewnątrz `role="tablist"`: `<li>` zachowuje rolę elementu listy, więc oznacz go `role="none"` albo zmień strukturę kodu.
3. Przenieś nagłówki, przyciski i inną niezwiązaną treść poza kontener.
4. Jeśli kontener jest celowo pusty podczas wczytywania treści, rozważ dodanie `aria-busy="true"` i wypełnienie go, zanim zostanie pokazany.
5. Jeśli element tak naprawdę nie zachowuje się jak ten widżet, usuń rolę i użyj zwykłego HTML.

## Przykłady

```html incorrect
<div role="listbox" tabindex="0" aria-label="Rozmiar">
  <div>Mały</div>
  <div>Średni</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Rozmiar">
  <div role="option" aria-selected="true">Mały</div>
  <div role="option" aria-selected="false">Średni</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Przegląd</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Przegląd</button></li>
</ul>
```
