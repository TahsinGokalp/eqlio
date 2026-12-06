---
title: Spraw, aby cele kliknięcia i dotyku były wystarczająco duże lub oddalone
criteria: 2.5.8
---

## Co to oznacza

Łącze, przycisk lub inna kontrolka jest mniejsza niż 24 na 24 piksele CSS i znajduje się tak blisko innej kontrolki, że wokół niej nie ma wystarczająco dużo miejsca. Małe cele ułożone ciasno obok siebie łatwo chybić, a drobne poślizgnięcie palca lub wskaźnika aktywuje niewłaściwy.

Mały cel jest dopuszczalny, jeśli ma wystarczająco dużo miejsca: wyobraź sobie koło o średnicy 24 pikseli wyśrodkowane na nim; to koło nie może dotykać innego celu ani koła innego małego celu. Istnieją też wyjątki, na przykład łącza w zdaniu, kontrolki, których rozmiar ustala przeglądarka, a nie strona, oraz sytuacje, gdy inna kontrolka na stronie robi to samo i ma wystarczający rozmiar.

## Kogo to dotyczy

- Osoby z drżeniem rąk, ograniczoną sprawnością manualną lub inną niepełnosprawnością ruchową.
- Osoby korzystające z ekranów dotykowych, zwłaszcza z większymi palcami lub w ruchu.
- Osoby słabowidzące, które powiększają ekran i posługują się wskaźnikiem mniej precyzyjnie.
- Osoby starsze oraz każdego, kto używa urządzenia z mniej precyzyjnym wskaźnikiem.

## Jak to naprawić

1. Nadaj kontrolce rozmiar co najmniej 24 na 24 piksele CSS za pomocą `min-width`, `min-height` lub dopełnienia (padding); w przypadku głównych czynności celuj w większy rozmiar.
2. Jeśli potrzebna jest mała ikona, zostaw ikonę małą, ale powiększ klikalny obszar wokół niej za pomocą dopełnienia.
3. W przeciwnym razie dodaj wystarczający odstęp między sąsiednimi celami, aby ich koła o średnicy 24 pikseli się nie nakładały.
4. Sprawdź, czy ma zastosowanie wyjątek, na przykład łącze w tekście ciągłym; jeśli tak, cel może pozostać bez zmian.

Kontrola mierzy rozmiar i odstępy celów w takiej postaci, w jakiej są narysowane. Nie zawsze oceni wyjątki, a cele nakładające się na inną treść mogą wymagać ręcznego sprawdzenia.

## Przykłady

```html incorrect
<button type="button" aria-label="Poprzedni" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Następny" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Poprzedni" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Następny" style="min-width: 24px; min-height: 24px">›</button>
```
