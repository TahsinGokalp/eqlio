---
title: Używaj unikalnych wartości id w elementach wskazywanych przez etykiety i ARIA
criteria: 4.1.2
---

## Co to oznacza

Dwa lub więcej elementów na stronie ma tę samą wartość `id`, a ta wartość jest używana przez `<label for>` lub atrybut ARIA, taki jak `aria-labelledby`, `aria-describedby` czy `aria-controls`. Wartość `id` powinna identyfikować dokładnie jeden element. Gdy tak nie jest, przeglądarka wybiera tylko jeden z nich, zwykle pierwszy, i odwołanie może trafić do niewłaściwego elementu.

W efekcie pole formularza otrzymuje niewłaściwą etykietę, przycisk jest opisany niezwiązanym komunikatem albo kontrolka wskazuje niewłaściwy panel. Na ekranie nic nie wygląda źle, ale technologia wspomagająca przekazuje użytkownikom coś innego niż to, co widzą.

Automatyczna kontrola wykrywa powtarzające się wartości `id`, do których są odwołania. Nie wie, który element miał być celem; trzeba to ustalić na podstawie treści.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć etykietę lub opis należący do innego pola.
- Użytkowników sterowania głosem, którzy mogą wypowiedzieć widoczną etykietę i odkryć, że przeglądarka ma dla pola inną nazwę.
- Osoby, które klikają etykietę, aby przenieść fokus do pola lub je przełączyć, gdy kliknięcie trafia do innego pola.

## Jak to naprawić

1. Wyszukaj na stronie każde zgłoszone `id` i znajdź wszystkie elementy, które go używają.
2. Nadaj każdemu elementowi własne `id` i zaktualizuj wskazujące je wartości `for`, `aria-labelledby`, `aria-describedby` lub `aria-controls`.
3. Gdy ten sam komponent występuje więcej niż raz, generuj wartości `id` w kodzie (na przykład licznikiem lub funkcją pomocniczą frameworka), zamiast wpisywać je na stałe.
4. Sprawdź, czy ukryte kopie, na przykład mobilna i komputerowa wersja tego samego formularza, nie używają tych samych wartości `id`.
5. Przetestuj poprawione pola czytnikiem ekranu, aby potwierdzić, że każde ogłasza właściwą etykietę.

## Przykłady

```html incorrect
<label for="qty">Liczba kubków</label>
<input id="qty" type="number">
<label for="qty">Liczba talerzy</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Liczba kubków</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Liczba talerzy</label>
<input id="qty-plates" type="number">
```
