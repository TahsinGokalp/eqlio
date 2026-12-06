---
title: Zapewnij napisy rozszerzone do filmów
criteria: 1.2.2
---

## Co to oznacza

Element `<video>` nie ma elementu `<track>` z `kind="captions"`. Jeśli film zawiera mowę lub ważne dźwięki, osoby, które nie słyszą ścieżki dźwiękowej, nie mają jak go śledzić.

Napisy rozszerzone pokazują wypowiadane słowa jako tekst zsynchronizowany z filmem, a także opisują istotne dźwięki, takie jak muzyka, śmiech czy dzwonek do drzwi. Zwykłe napisy, które tylko tłumaczą dialogi, to nie to samo, ponieważ zakładają, że widz słyszy pozostałe dźwięki.

## Kogo to dotyczy

- Osoby głuche i słabosłyszące.
- Osoby oglądające bez dźwięku, na przykład w bibliotece, w komunikacji publicznej lub z zepsutym głośnikiem.
- Osoby, które nie znają dobrze języka mówionego w filmie lub lepiej rozumieją, czytając.
- Osoby z niektórymi niepełnosprawnościami poznawczymi lub zaburzeniami uwagi, którym pomaga jednoczesne widzenie i słyszenie słów.

## Jak to naprawić

1. Utwórz plik napisów rozszerzonych, zwykle w formacie WebVTT, który obejmuje całą mowę, zmiany mówiących i ważne dźwięki.
2. Dodaj go do filmu za pomocą `<track kind="captions" src="…" srclang="…" label="…">`. Dodaj `default`, jeśli napisy rozszerzone mają być włączone od początku.
3. Porównaj napisy rozszerzone ze ścieżką dźwiękową: napisy rozszerzone tworzone automatycznie często zawierają błędy i wymagają redakcji.
4. Jeśli film nie ma dźwięku lub nie ma istotnych dźwięków, napisy rozszerzone nie są potrzebne; oznacz go jako wyciszony lub podaj, że nie ma dźwięku.
5. Jeśli film sam jest alternatywą multimedialną dla tekstu, który już jest na stronie, i jest wyraźnie jako taka oznaczony, napisy rozszerzone nie są wymagane.

Kontrola szuka tylko ścieżki napisów rozszerzonych. Nie oceni, czy napisy rozszerzone są dokładne, kompletne i zsynchronizowane, i nie widzi napisów rozszerzonych wtopionych w obraz. Musi je sprawdzić człowiek.

## Przykłady

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.pl.vtt" srclang="pl" label="Polski" default>
</video>
```
