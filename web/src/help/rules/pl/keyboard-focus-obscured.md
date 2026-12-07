---
title: Nie pozwól, aby przypięta treść zasłaniała element z fokusem
criteria: 2.4.11
---

## Co to oznacza

Gdy element otrzymuje fokus klawiatury, przynajmniej jego część musi pozostać widoczna. Przypięte nagłówki, banery z informacją o plikach cookie, przyciski czatu i inne elementy o stałym lub przyklejonym położeniu często pozostają na ekranie podczas przewijania strony i mogą zasłonić element, który właśnie otrzymał fokus.

Podczas skanowania prawdziwa przeglądarka przechodzi przez stronę klawiszem Tab. Kontrola zgłasza błąd, gdy element z fokusem jest całkowicie zasłonięty przez element o stałym lub przyklejonym położeniu, który ma własne tło. Zgłasza element do sprawdzenia, gdy element zasłaniający nie ma tła, ponieważ element z fokusem może nadal przez niego prześwitywać. Elementy zasłonięte tylko częściowo nie są zgłaszane.

Kontrola sprawdza stronę w stanie zaraz po wczytaniu. Banery, które pojawiają się później, lub menu otwierane nad treścią mogą zasłaniać fokus w innych sytuacjach, dlatego przejdź przez stronę klawiszem Tab także samodzielnie.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy tracą orientację, gdy element z fokusem znika za banerem.
- Osoby słabowidzące korzystające z powiększenia, u których przypięte elementy zajmują większą część ekranu.
- Osoby z trudnościami z uwagą lub pamięcią, które muszą widzieć, co zaraz aktywują.

## Jak to naprawić

1. Dodaj do przewijanego kontenera (często `html`) właściwość `scroll-padding-top` o wysokości przypiętego nagłówka, aby elementy z fokusem były przewijane do widoku poniżej niego.
2. Użyj `scroll-margin` dla elementów, które potrzebują dodatkowego miejsca, na przykład przed przypiętą stopką.
3. Umieszczaj banery z informacją o plikach cookie i inne banery tak, aby nie zasłaniały treści, na przykład u góry strony w normalnym przepływie dokumentu.
4. Pozwól zamykać banery i okna czatu i nie otwieraj ich ponownie na każdej stronie.
5. Przejdź przez stronę klawiszem Tab, także przy dużym powiększeniu, i sprawdź, czy element z fokusem jest zawsze widoczny.

## Przykłady

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
