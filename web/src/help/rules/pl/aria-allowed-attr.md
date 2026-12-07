---
title: Używaj tylko atrybutów ARIA pasujących do roli elementu
criteria: 4.1.2
---

## Co to oznacza

Element ma atrybut `aria-*`, którego jego rola nie obsługuje. Każda rola, niezależnie od tego, czy wynika z samego elementu HTML, czy z atrybutu `role`, ma zestaw stanów i właściwości, które mają dla niej sens. Przycisk można nacisnąć, pole wyboru można zaznaczyć, kartę można wybrać, ale przycisk nie może być „zaznaczony”, a nagłówek nie może być „rozwinięty”.

Gdy atrybut nie pasuje do roli, przeglądarki i technologia wspomagająca zwykle go ignorują. Autor chciał coś przekazać, na przykład stan włączony/wyłączony, ale użytkownik nigdy tego nie usłyszy. W niektórych połączeniach efekt jest gorszy: czytnik ekranu może ogłosić mylącą mieszankę stanów, która nie odpowiada temu, co widać na ekranie.

Kontrola porównuje każdy atrybut z listą dozwolonych dla roli. Nie wie, jaki był zamiar autora, dlatego trzeba samodzielnie ocenić, czy błędny jest atrybut, czy rola.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie otrzymują informacji o stanie albo słyszą stany bez sensu dla danej kontrolki.
- Użytkowników monitorów brajlowskich, do których docierają te same brakujące lub sprzeczne informacje.
- Użytkowników sterowania głosem i przełączników, których narzędzia opisują i obsługują kontrolki na podstawie ról i stanów.

## Jak to naprawić

1. Sprawdź, jaką rolę ma element. Bez atrybutu `role` jest to wbudowana rola elementu, na przykład `button` dla `<button>`.
2. Określ, co ma zostać przekazane. Jeśli przycisk przełączający ma informować o stanie „włączony” lub „wyłączony”, obsługiwanym atrybutem jest `aria-pressed`, a nie `aria-checked`.
3. Zastąp atrybut takim, który rola obsługuje, albo usuń go, jeśli nic nie trzeba przekazywać.
4. Jeśli widżet naprawdę zachowuje się jak inna kontrolka, zmień rolę (a najlepiej element) tak, aby do niej pasowała, na przykład użyj prawdziwego pola wyboru zamiast przycisku ze stanem zaznaczenia.
5. Atrybuty globalne, takie jak `aria-label`, `aria-describedby` i `aria-hidden`, są dozwolone w większości ról; ta reguła zwykle dotyczy atrybutów stanu.
6. Sprawdź wynik czytnikiem ekranu, aby upewnić się, że stan jest ogłaszany i aktualizuje się, gdy się zmienia.

## Przykłady

```html incorrect
<button type="button" aria-checked="true">Pogrubienie</button>
<h2 aria-expanded="false">Szczegóły wysyłki</h2>
```

```html correct
<button type="button" aria-pressed="true">Pogrubienie</button>
<h2><button type="button" aria-expanded="false">Szczegóły wysyłki</button></h2>
```
