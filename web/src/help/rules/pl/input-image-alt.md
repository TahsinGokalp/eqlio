---
title: Nadaj przyciskom graficznym tekst alternatywny, który mówi, co robią
criteria: 1.1.1, 4.1.2
---

## Co to oznacza

Element `<input type="image">` nie ma alternatywy tekstowej. Ten rodzaj pola to przycisk wysyłania narysowany za pomocą obrazu, więc obraz jest jego jedyną etykietą. Bez atrybutu `alt` (albo `aria-label` lub `aria-labelledby`) technologia wspomagająca nie ma czego ogłosić poza „przycisk” albo odczytuje nazwę pliku obrazu.

Ponieważ obraz działa jak przycisk, jego tekst alternatywny powinien opisywać czynność, a nie obraz. Ikona lupy powinna być ogłaszana jako „Szukaj”, a nie „Lupa”.

Kontrola może wykryć brakującą lub pustą alternatywę. Nie oceni, czy tekst odpowiada temu, co przycisk rzeczywiście robi, dlatego musi go sprawdzić człowiek.

## Kogo to dotyczy

- Osoby niewidome i słabowidzące korzystające z czytnika ekranu lub monitora brajlowskiego.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, aby aktywować przycisk.
- Osoby przeglądające strony z wyłączonymi obrazami lub takie, u których obrazy się nie wczytują; w przeciwnym razie widzą pustą kontrolkę.
- Osoby z niepełnosprawnością poznawczą, którym pomaga jasne słowo opisujące czynność.

## Jak to naprawić

1. Dodaj atrybut `alt` do każdego elementu `<input type="image">`.
2. Napisz, jaką czynność wykonuje przycisk: „Szukaj”, „Zaloguj się”, „Przejdź do kasy”.
3. Jeśli obraz zawiera tekst, umieść ten tekst w `alt`.
4. Nie używaj `alt=""`. W przeciwieństwie do obrazu dekoracyjnego przycisk graficzny zawsze potrzebuje nazwy, ponieważ jest kontrolką.
5. Rozważ użycie elementu `<button type="submit">` z `<img>` lub osadzonym SVG w środku; łatwiej go ostylować i nadać mu etykietę.

## Przykłady

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Wyszukiwane hasła">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Wyszukiwane hasła">
  <input type="image" src="/icons/magnifier.svg" alt="Szukaj">
</form>
```
