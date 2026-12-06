---
title: Używaj w atrybutach ARIA tylko dozwolonych wartości
criteria: 4.1.2
---

## Co to oznacza

Atrybut ARIA w tym elemencie ma wartość, na którą specyfikacja ARIA nie zezwala. Każdy atrybut ARIA oczekuje określonego rodzaju wartości: `true` lub `false`, jednego słowa z ustalonej listy, liczby albo `id` innego elementu. Gdy wartość nie pasuje, przeglądarki mogą zignorować atrybut lub przyjąć wartość domyślną, więc technologia wspomagająca otrzymuje błędne informacje albo nie otrzymuje ich wcale.

Typowe przyczyny to literówka (`aria-expanded="ture"`), słowo z niewłaściwej listy (`aria-live="on"`) lub odwołanie do `id`, którego nie ma na stronie (`aria-controls="menu-1"`, gdy menu ma inne `id`).

Automatyczna kontrola porównuje wartość z tym, na co pozwala specyfikacja, i wyszukuje wskazane wartości `id`. Nie oceni, czy poprawna wartość odpowiada temu, co kontrolka faktycznie robi, na przykład `aria-expanded="false"` w otwartym menu; należy to sprawdzić za pomocą technologii wspomagającej.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć niewłaściwy stan, na przykład zwinięte menu zgłoszone jako rozwinięte, albo nie usłyszeć stanu wcale.
- Użytkowników monitorów brajlowskich i innych technologii wspomagających, które odczytują te same właściwości.
- Użytkowników sterowania głosem, gdy uszkodzone odwołanie usuwa nazwę, którą by wypowiedzieli.

## Jak to naprawić

1. Porównaj zgłoszony atrybut z dozwolonymi dla niego wartościami. Stany logiczne przyjmują `true` lub `false`; atrybuty z listą słów, takie jak `aria-live`, przyjmują tylko wymienione słowa (`off`, `polite`, `assertive`).
2. Popraw pisownię i wielkość liter. Wartości zapisuje się małymi literami.
3. W atrybutach wskazujących inne elementy (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`) upewnij się, że każde wymienione `id` istnieje na stronie. Kilka wartości `id` oddzielaj spacjami, a nie przecinkami.
4. Jeśli wartość ustawia skrypt, upewnij się, że nigdy nie zapisuje pustego ciągu, `undefined` ani `null`.
5. Zamiast zostawiać atrybut ARIA z wartością tymczasową, usuń go całkowicie.

## Przykłady

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 produkty w koszyku</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 produkty w koszyku</div>
```
