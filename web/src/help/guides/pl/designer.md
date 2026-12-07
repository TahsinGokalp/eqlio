---
title: Dostępność dla projektantów
summary: Kontrast, rozmiar celu dotykowego, wskaźnik fokusu, nieopieranie się wyłącznie na kolorze oraz ruch.
---

Wiele barier powstaje, zanim zostanie napisany jakikolwiek kod: w kolorach palety, w rozmiarze przycisku, w wyglądzie stanu fokusu albo w animacji, której nie da się zatrzymać. Poprawienie ich w projekcie kosztuje znacznie mniej niż późniejsze poprawianie w każdym komponencie. Ten przewodnik opisuje, co ustalić w projekcie i przekazać w specyfikacji. Każda sekcja prowadzi do reguł, które to sprawdzają, i do kryteriów sukcesu, na których się opierają.

## Zapewnij tekstowi i kontrolkom wystarczający kontrast

Tekst potrzebuje współczynnika kontrastu co najmniej 4,5:1 względem tła; duży tekst (24 px albo około 18,7 px pogrubiony) potrzebuje 3:1. Obramowania pól i przycisków, ikony niosące znaczenie oraz wskaźnik fokusu potrzebują 3:1 względem tego, co jest obok nich. Jasnoszary tekst przykładowy w polach (placeholder) i biały tekst na jaskrawym kolorze marki to najczęstsze błędy.

- Sprawdź każdą parę kolorów tekstu i tła w palecie, w każdym motywie, zanim paleta będzie ostateczna. Narzędzie Eqlio „Kontrast kolorów” sprawdza całą paletę naraz.
- Tekst na obrazach i gradientach sprawdzaj w najjaśniejszym punkcie za nim albo umieść go na jednolitym tle.
- Wyłączone kontrolki są zwolnione z tego wymagania, ale nadal muszą być rozpoznawalne jako kontrolki.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Zadbaj, aby cele były wystarczająco duże

Małe, ciasno ułożone kontrolki są trudne do trafienia dla osób z drżeniem rąk, z ograniczoną sprawnością manualną lub korzystających z telefonu. Każdy cel potrzebuje co najmniej 24 na 24 piksele CSS albo tyle miejsca wokół siebie, by koło o średnicy 24 pikseli wyśrodkowane na nim nie dotykało innego celu. Na ekranach dotykowych staraj się, gdzie to możliwe, o 44 na 44.

- Spraw, aby klikalny był cały wiersz, cała karta lub cała etykieta, a nie tylko mała ikona lub tekst w środku.
- Zostaw odstęp między przyciskami z ikonami na paskach narzędzi i między łączami na gęstych listach.
- Łącza w tekście ciągłym są zwolnione z tego wymagania, ale unikaj umieszczania kilku krótkich łączy w jednym wierszu.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Zaprojektuj widoczny wskaźnik fokusu

Użytkownicy klawiatury śledzą fokus tak, jak użytkownicy myszy śledzą kursor. Jeśli stan fokusu zostanie usunięty albo prawie się nie zmienia, gubią się. Projektuj stan fokusu razem ze stanem po najechaniu kursorem, dla każdego interaktywnego komponentu, i upewnij się, że przypięte nagłówki i banery nigdy go nie zasłaniają.

- Użyj ciągłego obrysu o grubości co najmniej 2 px i kontraście 3:1 względem tła, z małym odsunięciem, aby nie dotykał elementu.
- Nie opieraj się wyłącznie na zmianie koloru lub słabym cieniu.
- Pokazuj go co najmniej przy fokusie klawiatury; `:focus-visible` pozwala go pominąć przy kliknięciach myszą.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Nie opieraj się wyłącznie na kolorze

Mniej więcej jeden mężczyzna na dwunastu nie widzi niektórych kolorów tak jak większość ludzi, a w trybach wymuszonych kolorów i na niektórych ekranach kolor znika całkowicie. Cokolwiek mówi kolor, musi to mówić także coś innego: tekst, ikona, wzór lub kształt.

- Podkreślaj łącza w tekście ciągłym albo odróżniaj je od otaczającego tekstu czymś więcej niż kolorem.
- Oznaczaj błędy, pola wymagane i stany tekstem lub ikoną, a nie tylko kolorem.
- Na wykresach opisuj linie i fragmenty bezpośrednio albo używaj wzorów, a nie tylko legendy kolorów.

```html incorrect
<p>Najpierw przeczytaj nasz <a href="/terms" style="color: #2563eb; text-decoration: none">regulamin</a>.</p>
<span style="color: #dc2626">Niepowodzenie</span>
```

```html correct
<p>Najpierw przeczytaj nasz <a href="/terms" style="color: #2563eb; text-decoration: underline">regulamin</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Niepowodzenie</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Pozwól układom dopasować się do ekranu, a tekstowi rosnąć

Ludzie powiększają stronę do 200 % i więcej, powiększają tekst albo zwiększają jego odstępy, aby móc go czytać. Projekt, który działa tylko w jednym rozmiarze, ukrywa treść albo nakłada ją na siebie. Projektuj dla widoku o szerokości 320 px i pozwól kontenerom rosnąć razem z tekstem zamiast ustalać ich wysokość na stałe.

- Przy 320 px treść przewija się tylko w jednym kierunku; tabele danych, mapy i diagramy mogą przewijać się w bok we własnym polu.
- Zostaw miejsce na przetłumaczony tekst, który może być o jedną trzecią dłuższy niż angielski.
- Nie wyłączaj powiększania na urządzeniach mobilnych.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Niech ruch będzie spokojny i pod kontrolą użytkownika

Poruszająca się, migająca lub przewijająca się treść odciąga wzrok od zadania, utrudnia czytanie osobom z zaburzeniami uwagi lub trudnościami w czytaniu, a duże ruchy mogą wywoływać mdłości u osób z zaburzeniami błędnika. Wszystko, co samo porusza się dłużej niż pięć sekund, musi mieć sposób na wstrzymanie, zatrzymanie lub ukrycie, a nic nie może błyskać częściej niż trzy razy na sekundę.

- Daj karuzelom i automatycznie odtwarzanym filmom widoczny przycisk pauzy i nie uruchamiaj ich z dźwiękiem.
- Respektuj ustawienie ograniczenia ruchu, dając spokojniejszą alternatywę, a nie tylko krótszą animację.
- Używaj ruchu, aby wyjaśnić zmianę, a nie aby dekorować.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
