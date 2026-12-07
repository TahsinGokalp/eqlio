---
title: Nadaj nazwę elementom oznaczonym jako obrazy
criteria: 1.1.1
---

## Co to oznacza

Element ma `role="img"`, ale nie ma alternatywy tekstowej: nie ma `aria-label`, `aria-labelledby` ani `title`. Rola mówi technologii wspomagającej, aby traktowała element i wszystko w jego wnętrzu jako jeden obraz, więc tekst i elementy podrzędne w środku są ukryte. Bez nazwy czytnik ekranu ogłasza „obraz” i nic więcej.

Często dotyczy to ikon rysowanych w CSS, obrazów tła, ocen w postaci gwiazdek, emoji oraz grup kształtów, które razem tworzą jeden obraz.

## Kogo to dotyczy

- Osoby niewidome i słabowidzące, które korzystają z czytnika ekranu lub monitora brajlowskiego.
- Użytkowników sterowania głosem, którzy potrzebują nazwy, aby wskazać obraz.
- Osoby korzystające z narzędzi czytających treść strony na głos.

## Jak to naprawić

1. Dodaj `aria-label` z krótkim opisem tego, co obraz przekazuje użytkownikowi, na przykład „Ocena 4 na 5”.
2. Jeśli opisuje go już widoczny tekst na stronie, użyj `aria-labelledby` z `id` tego tekstu.
3. Jeśli element jest dekoracyjny, usuń `role="img"` i ukryj go za pomocą `aria-hidden="true"` zamiast nadawać mu pustą nazwę.
4. Jeśli element jest prawdziwym obrazem, rozważ użycie elementu `<img>` z `alt` zamiast roli.
5. Nie polegaj wyłącznie na `title`: nie jest pokazywany użytkownikom klawiatury ani ekranów dotykowych, a niektóre czytniki ekranu go ignorują.

Kontrola może stwierdzić, czy nazwa istnieje. Nie oceni, czy nazwa mówi to, czego osoba widząca dowiedziałaby się z obrazu; musi to sprawdzić człowiek.

## Przykłady

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Ocena 4 na 5"></div>
<span role="img" aria-label="Świętowanie">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
