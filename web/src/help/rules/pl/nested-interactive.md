---
title: Nie umieszczaj kontrolki wewnątrz innej kontrolki
criteria: 4.1.2
---

## Co to oznacza

Element interaktywny, taki jak przycisk, zawiera inny element, który może przyjąć fokus klawiatury, na przykład łącze, pole formularza lub coś z `tabindex`. Niektóre role, w tym `button`, `checkbox`, `tab`, `switch` i `img`, traktują swoją zawartość jako zwykły tekst. Technologia wspomagająca odczytuje je jako jedną całość, więc kontrolka w środku jest przed nią ukryta.

W efekcie powstaje przystanek fokusu, który czytnik ekranu ogłasza bez nazwy lub z mylącą nazwą, albo kontrolka, do której nie da się dotrzeć lub której nie da się użyć. Kliknięcie może też uruchomić obie kontrolki naraz, więc wynik trudno przewidzieć.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć kontrolkę bez nazwy albo w ogóle nie usłyszeć kontrolki wewnętrznej.
- Użytkowników klawiatury, którzy natrafiają na dodatkowe lub nieoczekiwane przystanki tabulacji.
- Użytkowników sterowania głosem, którzy nie mogą wskazać wewnętrznej kontrolki po nazwie.
- Osoby korzystające z przełączników, które muszą przejść przez każdy przystanek fokusu.

## Jak to naprawić

1. Znajdź zewnętrzną kontrolkę i element przyjmujący fokus w jej wnętrzu.
2. Wyjmij wewnętrzną kontrolkę na zewnątrz, aby obie stały obok siebie, każda z własną nazwą.
3. Jeśli cały obszar ma działać jako jedna kontrolka, zachowaj jedną kontrolkę, a element wewnętrzny zamień na zwykłą treść (na przykład zastąp zagnieżdżone łącze tekstem).
4. Jeśli element wewnętrzny ma być klikalny tylko myszą, usuń jego `tabindex` i obsłuż kliknięcie w zewnętrznej kontrolce.
5. W przypadku karty, która jest łączem, a zawiera też przyciski, ustaw jako łącze tylko nagłówek, a pozostałe kontrolki umieść obok niego.

Kontrola wykrywa zagnieżdżenie w kodzie. Człowiek musi jednak zdecydować, której z dwóch kontrolek projekt naprawdę potrzebuje.

## Przykłady

```html incorrect
<button type="button">
  Pobierz raport
  <a href="/help/reports">Co to jest?</a>
</button>
```

```html correct
<button type="button">Pobierz raport</button>
<a href="/help/reports">Co to jest?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Akceptuję <a href="/terms">regulamin</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Akceptuję regulamin</label>
<a href="/terms">Przeczytaj regulamin</a>
```
