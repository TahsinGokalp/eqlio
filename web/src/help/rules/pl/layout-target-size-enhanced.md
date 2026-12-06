---
title: Spraw, aby kontrolki miały co najmniej 44 na 44 piksele CSS
criteria: 2.5.5
---

## Co to oznacza

Poziom AAA wymaga, aby cele kliknięcia i dotyku miały co najmniej 44 na 44 piksele CSS. W przeciwieństwie do kryterium sukcesu poziomu AA (24 na 24 piksele) nie ma tu wyjątku dotyczącego odstępów: mała kontrolka jest zgłaszana, nawet jeśli wokół niej jest wolne miejsce.

Kontrola mierzy każdy klikalny element na stronie w stanie po wczytaniu: łącza, przyciski, pola formularzy, elementy z rolą kontrolki, obsługą kliknięcia lub indeksem tabulacji oraz elementy, które ustawiają kursor w kształcie dłoni. Nie zgłasza łączy w zdaniu, których rozmiar wyznacza wiersz tekstu. Do sprawdzenia pozostawia pole formularza rysowane przez samą przeglądarkę, pole z etykietą, którą można kliknąć zamiast niego, oraz element rozpoznany jako klikalny tylko po kursorze w kształcie dłoni. Czy inna kontrolka na stronie robi to samo i ma wystarczający rozmiar albo czy rozmiar jest niezbędny, musi ocenić człowiek.

To jest kryterium sukcesu poziomu AAA. WCAG nie zaleca wymagania poziomu AAA jako ogólnej zasady dla całych witryn, a wyniki tej reguły nie zmieniają oceny.

## Kogo to dotyczy

- Osoby z drżeniem rąk, ograniczoną sprawnością manualną lub inną niepełnosprawnością ruchową.
- Osoby korzystające z ekranu dotykowego, wskaźnika nagłownego lub innych urządzeń wskazujących.
- Osoby słabowidzące, które powiększają ekran i posługują się wskaźnikiem mniej precyzyjnie.
- Każdego, kto korzysta z urządzenia w ruchu.

## Jak to naprawić

1. Nadaj kontrolce rozmiar co najmniej 44 na 44 piksele CSS za pomocą `min-width`, `min-height` lub dopełnienia (padding).
2. Jeśli potrzebna jest mała ikona, zostaw ikonę małą, ale powiększ klikalny obszar wokół niej za pomocą dopełnienia.
3. Jeśli mała kontrolka nie może urosnąć, zapewnij na tej samej stronie inną kontrolkę, która robi to samo i jest wystarczająco duża.

## Przykłady

```html incorrect
<button type="button" aria-label="Zamknij" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Zamknij" style="min-width: 44px; min-height: 44px">×</button>
```
