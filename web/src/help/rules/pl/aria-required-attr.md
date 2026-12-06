---
title: Dodaj stany i właściwości, których wymaga rola
criteria: 4.1.2
---

## Co to oznacza

Element ma `role`, która do działania potrzebuje określonych stanów lub właściwości ARIA, a co najmniej jednego z nich brakuje. Na przykład `role="checkbox"` i `role="switch"` wymagają `aria-checked`, `role="slider"` wymaga `aria-valuenow`, a `role="combobox"` wymaga `aria-expanded`. Elementy natywne, takie jak `<input type="checkbox">`, same przekazują te informacje; własne widżety zbudowane z `<div>` lub `<span>` muszą je zapewnić w kodzie.

Bez wymaganego atrybutu technologia wspomagająca nie może przekazać bieżącego stanu widżetu. Czytnik ekranu może powiedzieć „pole wyboru”, nie mówiąc, czy jest zaznaczone, albo „suwak” bez wartości, więc użytkownik nie wie, w jakim stanie jest kontrolka ani czy jego działanie cokolwiek zmieniło.

Kontrola wykrywa brakujące atrybuty. Nie oceni, czy ustawione wartości są aktualizowane podczas interakcji użytkownika, więc to nadal wymaga testów.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie słyszą, czy kontrolka jest włączona czy wyłączona, otwarta czy zamknięta, ani jaką ma wartość.
- Użytkowników monitorów brajlowskich, którzy tracą te same informacje o stanie.
- Użytkowników sterowania głosem i przełączników, których narzędzia mogą błędnie opisywać kontrolkę.

## Jak to naprawić

1. Jeśli to możliwe, użyj zamiast tego elementu natywnego: `<input type="checkbox">`, `<input type="range">` lub `<select>`. Wtedy stanem zarządza przeglądarka.
2. Jeśli pozostajesz przy własnym widżecie, dodaj każdy wymagany atrybut z poprawną wartością początkową, na przykład `aria-checked="false"`.
3. Aktualizuj atrybut w skrypcie przy każdej zmianie stanu, niezależnie od tego, czy nastąpiła za pomocą myszy, klawiatury czy dotyku.
4. Sprawdź, czy `role` jest tą, o którą chodziło. Jeśli wymagany atrybut nie ma sensu dla widżetu, widżet może potrzebować innej roli.
5. Przetestuj widżet czytnikiem ekranu, aby potwierdzić, że stan jest ogłaszany i zmienia się podczas obsługi.

## Przykłady

```html incorrect
<div role="checkbox" tabindex="0">Powiadamiaj mnie e-mailem o nowych wersjach</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Wybierz miasto</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Powiadamiaj mnie e-mailem o nowych wersjach</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Wybierz miasto</div>
```
