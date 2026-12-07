---
title: Pozwól powiększać stronę
criteria: 1.4.4
---

## Co to oznacza

Element `<meta name="viewport">` strony uniemożliwia powiększanie. Albo ustawia `user-scalable=no` (lub `0`), albo ustawia `maximum-scale` tak nisko, że strony nie da się powiększyć do dwukrotnego rozmiaru.

Na telefonach i tabletach powiększanie dwoma palcami jest często jedynym sposobem, aby mały tekst stał się czytelny. Gdy strona je wyłącza, osoby potrzebujące większego tekstu nie mają jak go uzyskać. Niektóre przeglądarki mobilne ignorują już te ustawienia, ale wiele aplikacji i osadzonych przeglądarek nadal je respektuje, więc strona nie powinna na tym polegać.

## Kogo to dotyczy

- Osoby słabowidzące, które powiększają tekst, aby go czytać.
- Osoby starsze oraz każdego, kto czyta na małym ekranie przy słabym oświetleniu.
- Osoby z trudnościami w czytaniu lub niepełnosprawnością poznawczą, którym łatwiej śledzić większy tekst.
- Osoby, które powiększają ekran, aby zobaczyć drobne szczegóły na obrazach, mapach lub wykresach.

## Jak to naprawić

1. Usuń `user-scalable=no` lub `user-scalable=0` z atrybutu `content`.
2. Usuń `maximum-scale` albo ustaw tę wartość na co najmniej `2` (lepsza jest wartość `5` lub wyższa, aby można było powiększać znacznie ponad dwukrotność).
3. Zachowaj `width=device-width, initial-scale=1`, czego potrzebuje większość responsywnych stron.
4. Sprawdź, czy układ nadal działa po powiększeniu: tekst powinien się dopasowywać, a nie być ucinany lub nachodzić na siebie.
5. Jeśli powiększanie wyłączono, aby układ nie przeskakiwał, na przykład gdy pole formularza otrzymuje fokus, usuń przyczynę, na przykład nadając polom formularza czcionkę o rozmiarze co najmniej 16px.

Kontrola odczytuje tylko ustawienia viewport. Nie oceni, czy strona nadal dobrze działa przy powiększeniu 200%, dlatego sprawdź to samodzielnie.

## Przykłady

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
