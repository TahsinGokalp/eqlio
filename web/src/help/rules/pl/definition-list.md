---
title: Umieszczaj w listach definicji tylko terminy i opisy
criteria: 1.3.1
---

## Co to oznacza

Element `<dl>` zawiera coś innego niż to, co może zawierać lista opisów. `<dl>` to lista grup nazw i wartości: każda grupa ma jeden lub więcej terminów `<dt>`, po których następuje jeden lub więcej opisów `<dd>`. Bezpośrednio w `<dl>` mogą się znajdować tylko elementy `<dt>` i `<dd>`, elementy `<div>`, z których każdy obejmuje jedną całą grupę, oraz `<script>` lub `<template>`.

Gdy bezpośrednio w liście znajduje się `<p>`, `<span>`, nagłówek lub luźny tekst albo gdy `<dd>` występuje przed jakimkolwiek `<dt>`, struktura jest uszkodzona. Technologia wspomagająca może podać niewłaściwą liczbę pozycji, pominąć treść lub nie połączyć terminów z ich opisami.

Automatyczna kontrola sprawdza strukturę kodu. Nie oceni, czy lista opisów jest w ogóle właściwym wyborem; to człowiek musi zdecydować, czy treść naprawdę jest zestawem terminów i wartości.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy dzięki strukturze listy słyszą, ile jest pozycji i który opis należy do którego terminu.
- Użytkowników monitorów brajlowskich, którzy otrzymują tę samą strukturę w innej postaci.
- Osoby korzystające z narzędzi do czytania lub przeformatowywania, które wymagają poprawnego kodu.

## Jak to naprawić

1. Upewnij się, że każdy element podrzędny `<dl>` to `<dt>`, `<dd>`, `<div>`, `<script>` lub `<template>`.
2. Zachowaj kolejność w każdej grupie: najpierw termin lub terminy `<dt>`, potem opis lub opisy `<dd>`.
3. Przenieś nagłówki, akapity i inną treść poza `<dl>` albo do wnętrza `<dd>`.
4. Jeśli do stylów potrzebny jest kontener, użyj `<div>` wokół dokładnie jednej grupy i umieść w nim tylko elementy `<dt>` i `<dd>`.
5. Jeśli treść nie jest zestawem terminów i wartości, użyj zamiast tego zwykłej listy lub akapitów.

## Przykłady

```html incorrect
<dl>
  <h3>Wysyłka</h3>
  <dd>Od 2 do 4 dni roboczych</dd>
  <dt>Czas dostawy</dt>
  <span>Zwroty: 30 dni</span>
</dl>
```

```html correct
<h3>Wysyłka</h3>
<dl>
  <dt>Czas dostawy</dt>
  <dd>Od 2 do 4 dni roboczych</dd>
  <div><dt>Zwroty</dt><dd>30 dni</dd></div>
</dl>
```
