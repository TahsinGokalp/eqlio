---
title: Nadaj każdemu klikalnemu obszarowi mapy odnośników alternatywę tekstową
criteria: 2.4.4, 4.1.2
---

## Co to oznacza

Mapa odnośników dzieli jeden obraz na kilka klikalnych obszarów, z których każdy jest określony przez element `<area>` z atrybutem `href`. Co najmniej jeden z tych obszarów nie ma tekstu, którego technologia wspomagająca mogłaby użyć jako jego nazwy: nie ma atrybutu `alt` albo `alt` jest pusty, a brakuje też `aria-label` lub `aria-labelledby`, które mogłyby uzupełnić tę lukę.

Każdy element `<area>` działa jak łącze. Gdy nie ma nazwy, czytnik ekranu może odczytać nazwę pliku lub adres URL albo ogłosić tylko „łącze”, więc użytkownik nie wie, dokąd ono prowadzi. Atrybut `alt` nadrzędnego elementu `<img>` nie nadaje nazw obszarom; każdy z nich potrzebuje własnej.

Kontrola wykrywa obszar zupełnie pozbawiony nazwy. Nie oceni, czy wpisany tekst rzeczywiście odpowiada opisywanemu obszarowi, dlatego należy porównać alternatywy z obrazem.

## Kogo to dotyczy

- Użytkowników czytników ekranu i monitorów brajlowskich, którzy słyszą każdy obszar jako łącze i wybierają je na podstawie nazwy.
- Użytkowników sterowania głosem, którzy potrzebują widocznej lub wypowiadanej nazwy, aby aktywować właściwy obszar.
- Osoby przeglądające strony z wyłączonymi obrazami, które zamiast obrazu mogą widzieć tylko tekst łączy.

## Jak to naprawić

1. Znajdź każdy element `<area>` z atrybutem `href` wewnątrz `<map>`.
2. Nadaj każdemu z nich atrybut `alt`, który mówi, dokąd prowadzi łącze lub co robi, na przykład nazwę obszaru lub strony, którą otwiera.
3. Zadbaj, aby nazwy były na tyle różne, by dało się odróżnić obszary wyświetlone poza kontekstem.
4. Zachowaj też `alt` elementu `<img>`; powinien opisywać obraz jako całość, na przykład „Mapa działów sklepu”.
5. Jeśli obszary mają proste kształty, rozważ zastąpienie mapy odnośników zwykłymi łączami nałożonymi na obraz albo prostą listą łączy obok niego. Często łatwiej je ostylować i dostosować do małych ekranów.
6. Element `<area>` bez `href` nie jest łączem i ta reguła go nie sprawdza.

## Przykłady

```html incorrect
<img src="/images/floor-plan.png" alt="Plan sklepu" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Plan sklepu" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Dział ogrodniczy">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Dział kuchenny">
</map>
```
