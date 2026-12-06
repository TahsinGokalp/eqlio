---
title: Umieszczaj pozycje widżetu w kontenerze, do którego należą
criteria: 1.3.1
---

## Co to oznacza

Element ma `role`, która ma sens tylko wewnątrz określonego rodzaju kontenera, ale się w nim nie znajduje. Na przykład `tab` musi być w `tablist`, `option` w `listbox` lub w `group` wewnątrz niego, `listitem` w `list`, `menuitem` w `menu` lub `menubar`, `treeitem` w `tree`, a `row` w `table`, `grid`, `treegrid` lub `rowgroup`.

Pozycja i jej kontener działają jako całość. Technologia wspomagająca korzysta z kontenera, aby podać, ile jest pozycji, w którym miejscu zestawu znajduje się bieżąca i którymi klawiszami przechodzi się między nimi. Pozycja bez kontenera może zostać ogłoszona bez tego kontekstu, z niewłaściwą rolą albo w ogóle nie jako element interaktywny.

Kontrola szuka wymaganego kontenera wśród elementów nadrzędnych pozycji. Nie oceni, czy cały widżet zachowuje się tak, jak obiecują jego role, więc nadal potrzebne są testy klawiaturą i czytnikiem ekranu.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie słyszą położenia, na przykład „karta 2 z 4”, i mogą nie rozpoznać pozycji jako części jednej kontrolki.
- Użytkowników monitorów brajlowskich, z tego samego powodu.
- Użytkowników klawiatury, gdy oczekiwana obsługa klawiszy strzałek jest powiązana z kontenerem.

## Jak to naprawić

1. Otocz pozycje elementem z wymaganą rolą kontenera, na przykład `role="tablist"` wokół zestawu kart.
2. Sprawdź, czy pomiędzy nimi nie ma elementów dodających własną rolę, takich jak `<ul>` lub `<li>`, i usuń tę rolę albo ustaw `role="none"`, aby nie przerywać powiązania.
3. Jeśli pozycje są renderowane w innym komponencie niż ich kontener, upewnij się, że w końcowym kodzie są nadal poprawnie zagnieżdżone.
4. Jeśli element tak naprawdę nie jest częścią takiego widżetu, usuń jego rolę i użyj zwykłego HTML.
5. Nadaj kontenerowi nazwę, na przykład za pomocą `aria-label`, gdy na stronie jest kilka podobnych widżetów.

## Przykłady

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Przegląd</button>
  <button role="tab" aria-selected="false">Opinie</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Szczegóły produktu">
  <button role="tab" aria-selected="true">Przegląd</button>
  <button role="tab" aria-selected="false">Opinie</button>
</div>
```
