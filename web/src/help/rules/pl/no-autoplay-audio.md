---
title: Nie odtwarzaj dźwięku automatycznie bez możliwości jego zatrzymania
criteria: 1.4.2
---

## Co to oznacza

Element `<video>` lub `<audio>` ma atrybut `autoplay` i po otwarciu strony odtwarza dźwięk dłużej niż trzy sekundy, a element nie ma kontrolki, która pozwala go wstrzymać lub ściszyć.

Dźwięk, który zaczyna się sam, konkuruje ze wszystkim innym, czego słucha użytkownik. Użytkownikom czytników ekranu może zagłuszyć mowę, na której polegają, aby znaleźć właśnie tę kontrolkę, która by go zatrzymała.

## Kogo to dotyczy

- Użytkowników czytników ekranu, których mowa syntetyczna jest zagłuszana przez dźwięk strony.
- Osoby z zaburzeniami uwagi lub niepełnosprawnością poznawczą, które łatwo rozprasza nieoczekiwany dźwięk.
- Osoby z aparatami słuchowymi lub wrażliwe na hałas.
- Każdego, kto przebywa w cichym miejscu, w pracy lub w przestrzeni publicznej.

## Jak to naprawić

1. Usuń `autoplay` i pozwól użytkownikowi samodzielnie rozpocząć odtwarzanie.
2. Jeśli multimedia muszą startować same, dodaj atrybut `muted`, aby odtwarzały się bez dźwięku, dopóki użytkownik go nie włączy.
3. Dodaj atrybut `controls` albo własne, wyraźnie opisane przyciski pauzy i głośności umieszczone przed multimediami, aby łatwo było je znaleźć.
4. Jeśli dźwięk jest krótki, utrzymaj go poniżej trzech sekund i nie zapętlaj go.
5. Upewnij się, że kontrolka zatrzymuje tylko dźwięk strony, a nie zmienia głośności całego urządzenia.

Kontrola sprawdza atrybuty elementu oraz, gdy to możliwe, długość nagrania. Nie zawsze zna długość z góry ani nie wie, czy własna kontrolka w innym miejscu strony zatrzymuje dźwięk, dlatego może poprosić o ręczne potwierdzenie.

## Przykłady

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
