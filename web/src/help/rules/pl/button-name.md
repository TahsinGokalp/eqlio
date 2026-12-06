---
title: Nadaj każdemu przyciskowi dostępną nazwę
criteria: 4.1.2
---

## Co to oznacza

Element `<button>` lub element z `role="button"` nie ma dostępnej nazwy. Technologia wspomagająca ogłasza go tylko jako „przycisk”, więc użytkownicy nie wiedzą, co robi, zanim go naciśną.

Zdarza się to często w przyciskach z ikonami: zamykający znak „X” narysowany w SVG, ikona menu „hamburger” albo przycisk, którego jedyną treścią jest obraz bez tekstu `alt`. Zdarza się to również wtedy, gdy etykieta istnieje, ale jest ukryta przez `aria-hidden="true"` lub `display: none`.

Automatyczna kontrola wykrywa przyciski zupełnie pozbawione nazwy. Nie oceni, czy nazwa ma sens; „Kliknij”, „Przycisk” czy „Ikona” przechodzą kontrolę, ale nic użytkownikom nie mówią. Nazwy należy przeczytać samodzielnie.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą „przycisk” bez żadnej wskazówki, jakie działanie wykonuje.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, aby nacisnąć przycisk.
- Osoby, które poruszają się po stronie za pomocą listy kontrolek przeglądarki, na której przyciski bez nazwy wyglądają identycznie.

## Jak to naprawić

1. Zawsze, gdy to możliwe, umieść w przycisku widoczny tekst. Pomaga to wszystkim, nie tylko użytkownikom technologii wspomagających.
2. W przycisku zawierającym tylko ikonę dodaj `aria-label` z działaniem („Zamknij”, „Otwórz menu”) albo umieść w nim tekst ukryty wizualnie, a dekoracyjnej ikonie ustaw `aria-hidden="true"`.
3. Jeśli przycisk zawiera `<img>`, nadaj obrazowi `alt` opisujący działanie.
4. W `<input type="button">` lub `<input type="submit">` ustaw atrybut `value`.
5. Nazwij działanie, a nie ikonę: „Szukaj”, a nie „Lupa”.
6. Gdy kilka przycisków robi podobne rzeczy, nadaj każdemu inną nazwę, na przykład „Usuń niebieski kubek” zamiast pięciu przycisków „Usuń”.

## Przykłady

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Zamknij"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Szukaj"></button>
```
