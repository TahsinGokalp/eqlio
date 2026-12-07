---
title: Nadaj obrazom SVG alternatywę tekstową
criteria: 1.1.1
---

## Co to oznacza

Element `<svg>` ma `role="img"` (lub podobną rolę obrazu), ale nie ma alternatywy tekstowej. Nie ma elementu podrzędnego `<title>`, `aria-label` ani `aria-labelledby`. Rola mówi technologii wspomagającej, aby traktowała rysunek jako jeden obraz, więc czytnik ekranu ogłasza „obraz” i nie mówi, co on przedstawia.

Osadzone SVG służy do logo, ikon, wykresów i ilustracji. Jeśli rysunek niesie znaczenie, to znaczenie musi być dostępne jako tekst.

## Kogo to dotyczy

- Osoby niewidome i słabowidzące, które korzystają z czytnika ekranu lub monitora brajlowskiego.
- Użytkowników sterowania głosem, gdy SVG jest jedyną zawartością łącza lub przycisku.
- Osoby korzystające z narzędzi czytających treść strony na głos.

## Jak to naprawić

1. Dodaj `<title>` z krótkim opisem jako pierwszy element podrzędny `<svg>` albo dodaj `aria-label` do `<svg>`.
2. Jeśli opisuje go już widoczny podpis, wskaż `id` tego podpisu za pomocą `aria-labelledby`.
3. W przypadku wykresu lub diagramu zachowaj krótką nazwę, a pełne szczegóły podaj w pobliskim tekście lub w tabeli.
4. Jeśli SVG jest dekoracyjne lub powtarza widoczny tekst obok, usuń `role="img"` i dodaj zamiast tego `aria-hidden="true"`.
5. Wewnątrz łącza lub przycisku nazwa powinna opisywać czynność, na przykład „Szukaj”, a nie kształt, na przykład „Lupa”.

Kontrola może stwierdzić, że nazwa istnieje. Nie oceni, czy nazwa odpowiada obrazowi; musi to ocenić człowiek.

## Przykłady

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Ostrzeżenie</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
