---
title: Spraw, aby klikalne elementy były dostępne z klawiatury
criteria: 2.1.1
---

## Co to oznacza

Wszystko, co można zrobić myszą, musi być możliwe także za pomocą klawiatury. Element `<div>` lub `<span>`, który reaguje na kliknięcia, wygląda jak przycisk, ale przeglądarka nie pozwala, aby trafił do niego fokus klawiatury, więc użytkownicy klawiatury nie mogą z niego skorzystać.

Kontrola zgłasza do sprawdzenia elementy, które wyglądają na klikalne, ponieważ mają kursor w kształcie dłoni lub atrybut `onclick`, ale nie mogą przyjąć fokusu klawiatury i nie zawierają niczego, co może go przyjąć. Nigdy nie zgłasza błędu: sam kursor w kształcie dłoni nie dowodzi, że element cokolwiek robi, a ta sama czynność może być dostępna w inny sposób.

Procedur obsługi kliknięć dodanych skryptami nie widać w kodzie strony, więc kontrola może przeoczyć niektóre elementy. Aby je znaleźć, przetestuj stronę za pomocą klawiatury.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy nie mogą dotrzeć do kontrolki ani jej aktywować.
- Osoby korzystające z przełączników lub innych urządzeń wejściowych działających jak klawiatura.
- Użytkowników czytników ekranu, którzy nie dowiadują się, że element jest kontrolką.
- Użytkowników sterowania głosem, którzy mogą nie być w stanie nazwać elementu.

## Jak to naprawić

1. Do czynności używaj `<button>`, a do łączy `<a href>`. Mogą przyjąć fokus i działają z klawiszem Enter i spacją bez dodatkowego kodu.
2. Jeśli musisz zbudować własną kontrolkę, nadaj jej `tabindex="0"`, odpowiednią `role` (na przykład `role="button"`) i obsługę klawiszy Enter i spacji.
3. Nadaj kontrolce widoczny wskaźnik fokusu i dostępną nazwę.
4. Usuń kursor w kształcie dłoni z elementów, które po kliknięciu nic nie robią.

## Przykłady

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Dodaj do koszyka</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Dodaj do koszyka</button>
```
