---
title: Używaj poprawnych wartości autocomplete w polach z danymi osobowymi
criteria: 1.3.5
---

## Co to oznacza

Pole formularza ma atrybut `autocomplete`, którego wartości przeglądarka nie rozpoznaje albo wartość nie pasuje do typu pola. HTML definiuje ustalony zestaw tokenów, takich jak `name`, `email`, `tel`, `street-address` i `postal-code`. Gdy pole poprawnie używa jednego z nich, przeglądarki mogą wypełnić je zapisanymi danymi, a narzędzia wspomagające mogą dodać do niego znane ikony lub etykiety.

Wymyślona wartość (`autocomplete="mail"`), literówka, tokeny w złej kolejności albo token niezgodny z typem pola (na przykład `autocomplete="email"` w polu wyboru) sprawiają, że nic z tego nie działa.

Automatyczna kontrola potwierdza, że wartość jest poprawna i pasuje do typu pola. Nie oceni, czy w polu zbierającym dane osobowe w ogóle brakuje `autocomplete` ani czy token opisuje to, o co pole naprawdę pyta. Oba te aspekty należy sprawdzić ręcznie.

## Kogo to dotyczy

- Osoby z niepełnosprawnościami ruchowymi, dla których pisanie jest powolne lub męczące, a autouzupełnianie oszczędza realny wysiłek.
- Osoby z niepełnosprawnościami poznawczymi lub zaburzeniami pamięci, którym może być trudno przypomnieć sobie lub poprawnie zapisać dane takie jak kod pocztowy.
- Osoby korzystające z narzędzi, które dodają symbole lub uproszczone etykiety do znanych typów pól.
- Użytkowników urządzeń mobilnych, którzy korzystają na mniejszej liczbie naciśnięć klawiszy.

## Jak to naprawić

1. Dla każdego pola z pytaniem o użytkownika wybierz token odpowiadający jego celowi: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` i tak dalej.
2. Popraw pisownię i kolejność. Części opcjonalne występują na początku: nazwa sekcji (`section-…`), potem `shipping` lub `billing`, potem `home`, `work` lub `mobile` dla pól kontaktowych, a na końcu token pola.
3. Upewnij się, że token pasuje do typu pola; `tel` należy do pola tekstowego lub telefonicznego, a nie liczbowego.
4. Używaj `autocomplete="off"` tylko wtedy, gdy istnieje rzeczywisty powód, na przykład kod jednorazowy; jest to wartość poprawna, ale odbiera korzyści.
5. Nie używaj `autocomplete` do przechowywania własnych oznaczeń; użyj zamiast tego atrybutu `data-`.

## Przykłady

```html incorrect
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Kod pocztowy</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Kod pocztowy</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
