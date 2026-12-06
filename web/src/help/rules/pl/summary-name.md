---
title: Nadaj podsumowaniu każdej rozwijanej sekcji widoczny tekst
criteria: 4.1.2
---

## Co to oznacza

Element `<summary>`, czyli klikalny nagłówek sekcji `<details>`, nie ma tekstu, który mogłaby odczytać technologia wspomagająca. Może zawierać tylko ikonę, obraz bez alternatywy tekstowej albo nic.

Element `<summary>` działa jak przycisk, który otwiera i zamyka sekcję. Bez nazwy czytnik ekranu ogłasza rozwijaną kontrolkę, ale nie mówi, co ona otwiera, więc użytkownik musi otworzyć każdą sekcję, aby dowiedzieć się, co jest w środku.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą kontrolkę bez nazwy.
- Użytkowników sterowania głosem, którzy nie mają czego wypowiedzieć, aby aktywować kontrolkę.
- Osoby widzące, gdy jedyne, co widzą, to niewyjaśniona ikona.

## Jak to naprawić

1. Umieść wewnątrz `<summary>` krótki, widoczny tekst, który mówi, co zawiera sekcja, na przykład „Koszty wysyłki”.
2. Jeśli `<summary>` zawiera obraz, nadaj obrazowi alternatywę tekstową, na przykład `alt` w elemencie `<img>`.
3. Jeśli ikona obok tekstu jest tylko dekoracją, ukryj ją za pomocą `aria-hidden="true"`.
4. Tylko wtedy, gdy widoczny tekst nie jest możliwy, dodaj `aria-label` do `<summary>`; widoczny tekst jest jaśniejszy dla wszystkich.
5. Upewnij się, że każde podsumowanie na stronie jest inne, aby dało się odróżnić sekcje.

Kontrola może stwierdzić, czy `<summary>` ma nazwę. Czy ta nazwa opisuje ukrytą treść, musi ocenić człowiek.

## Przykłady

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Zamówienia powyżej 50 euro wysyłamy bezpłatnie.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Koszty wysyłki</summary>
  <p>Zamówienia powyżej 50 euro wysyłamy bezpłatnie.</p>
</details>
```
