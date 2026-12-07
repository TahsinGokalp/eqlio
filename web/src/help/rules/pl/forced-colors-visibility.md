---
title: Zachowaj widoczność krawędzi kontrolek i ikon przy wymuszonych kolorach
criteria: 1.4.11
---

## Co to oznacza

Przy wymuszonych kolorach, na przykład w motywie o wysokim kontraście w systemie Windows, przeglądarka zastępuje kolory strony niewielkim zestawem wybranym przez użytkownika. Kolory tła przyjmują kolor tła motywu, a gradienty tła i cienie elementów są usuwane. Przycisk lub pole, których kształt był widoczny tylko dzięki jednemu z nich, tracą krawędź i nie widać już, gdzie się znajdują. Ikona narysowana jako kolorowy kształt może zmienić się w płaski blok jednego koloru albo zniknąć.

Ta kontrola działa tylko wtedy, gdy projekt włącza tryb wymuszonych kolorów. Podczas skanowania prawdziwa przeglądarka włącza `forced-colors: active`. Kontrola zgłasza kontrolki, takie jak przyciski, pola formularza i elementy z `role="button"`, które nie mają obramowania, a ich kształt był widoczny tylko dzięki kolorowi tła, gradientowi lub cieniowi. Zgłasza też małe obrazy bez tekstu, takie jak ikony SVG, ikony z maską CSS i ikony tła o rozmiarze do 96 pikseli, które stają się jednolitą plamą koloru. Typowym przypadkiem jest ikona narysowana za pomocą `mask-image` i `background-color`.

Każdy wynik pozostaje do sprawdzenia: kontrola widzi, że krawędź lub obraz się zmieniły, ale nie to, czy nadal można korzystać z kontrolki. W tym samym trybie skaner porównuje też każdy element przyjmujący fokus z fokusem i bez niego, a fokus, którego nie widać, zgłasza w ramach reguły klawiatury `keyboard-focus-visible`, również do sprawdzenia.

## Kogo to dotyczy

- Osoby słabowidzące, które czytają ekran w motywie o wysokim kontraście.
- Osoby z nadwrażliwością na światło lub migreną, które korzystają z ciemnych wymuszonych kolorów.
- Osoby mające trudności w czytaniu, które wybierają własne kolory, aby zmniejszyć zmęczenie wzroku.

## Jak to naprawić

1. Nadaj przyciskom i polom przezroczyste obramowanie, na przykład `border: 1px solid transparent`. Wymuszone kolory sprawiają, że staje się ono widoczne.
2. Rysuj ikony SVG z użyciem `currentColor`, aby przyjmowały kolor tekstu wybrany przez użytkownika.
3. W przypadku ikon rysowanych maską CSS ustaw `background-color: CanvasText` lub `ButtonText` wewnątrz `@media (forced-colors: active)` albo ostrożnie użyj `forced-color-adjust`.
4. Nie polegaj na `box-shadow` przy fokusie ani przy krawędzi kontrolki; użyj `outline`, który wymuszone kolory zachowują.
5. Samodzielnie włącz motyw o wysokim kontraście i sprawdź, czy każda kontrolka i ikona są nadal widoczne.

## Przykłady

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
