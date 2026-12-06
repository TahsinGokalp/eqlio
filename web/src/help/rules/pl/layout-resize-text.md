---
title: Zachowaj cały tekst przy powiększeniu strony do 200 %
criteria: 1.4.4
---

## Co to oznacza

Osoby słabowidzące powiększają strony, aby tekst był większy. Przy powiększeniu 200 % cały tekst musi nadal być dostępny: żadna jego część nie może zostać ucięta, ukryta za inną treścią ani nachodzić na inny tekst.

Podczas skanowania prawdziwa przeglądarka układa stronę tak jak przy powiększeniu 200 %, z obszarem wyświetlania o połowę węższym i o połowę niższym w pikselach CSS, tak jak robi to przeglądarka. Kontrola porównuje tekst przed i po. Zgłasza błąd dla każdego pola z ukrytym nadmiarem, które teraz ucina tekst wcześniej pokazany w całości, zwykle pola o stałej wysokości lub szerokości, które nie mieści już swojego tekstu.

Tekst skrócony wielokropkiem lub ograniczeniem liczby wierszy oraz tekst, który teraz nachodzi na inny tekst, pozostają do sprawdzenia. Gdy pierwszy rozmiar ekranu w skanowaniu jest węższy niż 640 pikseli, kontrola nie jest uruchamiana: połowa tej szerokości byłaby węższa niż 320 pikseli, które obejmuje już kontrola dopasowania do ekranu. Kontrola nie testuje powiększania samego tekstu, które oferują niektóre przeglądarki; sprawdź to ręcznie.

## Kogo to dotyczy

- Osoby słabowidzące, które powiększają stronę, aby ją czytać.
- Osoby starsze, które wolą większy tekst.
- Osoby czytające na małych lub odległych ekranach.

## Jak to naprawić

1. Używaj jednostek względnych (`rem`, `em`, `%`) dla rozmiarów czcionek i pól zawierających tekst.
2. Nie nadawaj polom zawierającym tekst stałej `height` ani `width` razem z `overflow: hidden`.
3. Pozwól nawigacji i paskom narzędzi zawijać się lub zwijać do menu przy wąskich szerokościach.
4. Nie blokuj powiększania za pomocą `maximum-scale` lub `user-scalable=no` w elemencie meta viewport.
5. Powiększ stronę w przeglądarce do 200 % i sprawdź, czy cały tekst jest pokazany w całości.

## Przykłady

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
