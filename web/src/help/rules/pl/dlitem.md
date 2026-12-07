---
title: Umieszczaj terminy i opisy wewnątrz listy definicji
criteria: 1.3.1
---

## Co to oznacza

Element `<dt>` lub `<dd>` nie znajduje się wewnątrz `<dl>`. Te elementy mają znaczenie tylko jako części listy opisów: `<dt>` nazywa termin, a `<dd>` podaje jego opis lub wartość. Poza `<dl>` są niepoprawne, a przeglądarki nie udostępniają ich jako pozycji listy, więc powiązanie między każdym terminem a jego opisem ginie.

Element `<div>` obejmujący termin i jego opis jest dozwolony, ale tylko wtedy, gdy sam jest bezpośrednim elementem podrzędnym `<dl>`. Ten problem często pojawia się, gdy komponent generuje pary `<dt>` i `<dd>`, a otaczającego `<dl>` brakuje lub zastąpiono go innym elementem.

Automatyczna kontrola wykrywa źle umieszczone elementy. Nie rozstrzygnie, czy chodziło o listę opisów, czy o coś innego; to kwestia oceny treści.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie słyszą już, że treść jest listą, ile ma pozycji ani która wartość należy do którego terminu.
- Użytkowników monitorów brajlowskich, którzy tracą tę samą strukturę.
- Osoby korzystające z narzędzi zmieniających wygląd lub upraszczających strony, które wymagają poprawnego kodu.

## Jak to naprawić

1. Otocz elementy `<dt>` i `<dd>` elementem `<dl>`.
2. Jeśli do grupowania pary na potrzeby stylów używasz `<div>`, upewnij się, że ten `<div>` znajduje się bezpośrednio w `<dl>` i zawiera tylko elementy `<dt>` i `<dd>`.
3. Sprawdź szablony i komponenty, które generują pary osobno, i dodaj `<dl>` w elemencie nadrzędnym, który je renderuje.
4. Jeśli treść tak naprawdę nie jest zestawem terminów i opisów, zastąp `<dt>` i `<dd>` nagłówkami i akapitami albo zwykłą listą.

## Przykłady

```html incorrect
<div class="specs">
  <dt>Waga</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Waga</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Kolor</dt><dd>Butelkowa zieleń</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Kolor</dt><dd>Butelkowa zieleń</dd></div>
</dl>
```
