---
title: Dostępność dla programistów
summary: Semantyczny HTML, obsługa klawiaturą, kiedy zrezygnować z ARIA, formularze i zarządzanie fokusem.
---

Większość barier powstaje w kodzie i większości z nich można w kodzie uniknąć. Przeglądarka już daje natywnym elementom rolę, nazwę, obsługę klawiaturą i fokus; praca polega głównie na tym, aby tego nie odbierać. Ten przewodnik opisuje nawyki, które zapobiegają problemom wykrywanym przez Eqlio najczęściej. Każda sekcja prowadzi do reguł, które to sprawdzają, i do kryteriów sukcesu, na których się opierają.

## Zacznij od elementu, który już robi to, czego potrzebujesz

Do elementu `<button>` można przejść klawiszem Tab, aktywować go klawiszem Enter i spacją, a jest on ogłaszany jako przycisk. Element `<div>` z obsługą kliknięcia nie robi nic z tych rzeczy, dopóki nie odbuduje się tego ręcznie, a odbudowana wersja jest zwykle niekompletna. Używaj `<a href>`, aby gdzieś przejść, a `<button>`, aby coś zrobić. Oznaczaj listy jako listy, nagłówki jako nagłówki, a obszary strony elementami `<header>`, `<nav>`, `<main>` i `<footer>`.

- Nadaj każdemu przyciskowi i łączu nazwę w jego tekście albo w `aria-label`, gdy pokazuje tylko ikonę.
- Nie umieszczaj elementu interaktywnego wewnątrz innego, na przykład przycisku wewnątrz łącza.
- Trzymaj `<li>` wewnątrz `<ul>` lub `<ol>`, a `<dt>` i `<dd>` wewnątrz `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Zapisz</div>
<a href="/cart"><button>Koszyk</button></a>
```

```html correct
<button type="button" onclick="save()">Zapisz</button>
<a href="/cart">Koszyk</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Spraw, aby wszystko działało z klawiatury

Wszystko, co można zrobić myszą, musi dać się zrobić także klawiaturą, w sensownej kolejności i bez utknięcia. Natywne kontrolki robią to bez dodatkowej pracy. Własne widżety potrzebują `tabindex="0"`, aby dało się do nich przejść, obsługi klawiszy Enter, spacji i strzałek tam, gdzie wzorzec tego oczekuje, oraz wyjścia klawiszem Escape lub Tab.

- Nie używaj dodatniego `tabindex`; psuje on kolejność strony.
- Przewijany obszar bez elementów przyjmujących fokus w środku potrzebuje `tabindex="0"`, aby można go było przewijać klawiaturą.
- Sprawdź to samodzielnie: odłóż mysz i przejdź przez stronę klawiszami Tab, Shift+Tab, Enter, spacją i Escape.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Dziennik aktywności">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Używaj ARIA tylko tam, gdzie HTML nie wystarcza

ARIA zmienia to, co ogłasza technologia wspomagająca; nie dodaje zachowania. Błędna rola lub błędny stan są gorsze niż ich brak, bo obiecują coś, czego element nie robi. Pierwsza zasada ARIA brzmi: nie używaj jej, gdy istnieje natywny element lub atrybut.

- Nie dodawaj roli, którą element już ma, na przykład `role="button"` dla `<button>`.
- Używaj tylko istniejących ról, atrybutów i wartości, i tylko w elementach, które na nie pozwalają.
- Nigdy nie ukrywaj elementu przyjmującego fokus za pomocą `aria-hidden="true"`; użytkownicy klawiatury nadal do niego docierają, ale czytniki ekranu nic nie mówią.
- Gdy używasz roli, dodaj wszystko, czego ona wymaga, na przykład `aria-checked` dla `role="checkbox"`, i aktualizuj stany w skrypcie.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Wysyłaj mi aktualności</div>
<a href="/help" aria-hidden="true">Pomoc</a>
```

```html correct
<label><input type="checkbox" name="updates"> Wysyłaj mi aktualności</label>
<a href="/help">Pomoc</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Nadaj etykietę każdemu polu formularza

Pole potrzebuje widocznej etykiety powiązanej z nim w kodzie, aby czytniki ekranu ją ogłaszały, a kliknięcie etykiety przenosiło fokus do pola. Tekst przykładowy w polu (`placeholder`) nie jest etykietą: znika, gdy tylko ktoś zacznie pisać. Grupuj powiązane przyciski opcji i pola wyboru w elemencie `<fieldset>` z `<legend>`.

- Połącz etykietę z polem za pomocą `<label for>` albo obejmując nią pole.
- Umieszczaj podpowiedzi i komunikaty o błędach obok pola i łącz je z nim przez `aria-describedby`; dla pola z błędem ustaw `aria-invalid="true"`.
- Dodaj `autocomplete` z prawidłową wartością w polach dotyczących użytkownika, takich jak `email` lub `postal-code`.
- Napisz tekstem, co poszło nie tak i jak to poprawić; sama czerwona ramka nie wystarczy.

```html incorrect
<input type="email" placeholder="E-mail">
<span class="error">Nieprawidłowy</span>
```

```html correct
<label for="email">E-mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Wpisz adres e-mail, na przykład imie@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Zarządzaj fokusem, gdy strona się zmienia

Gdy skrypt zmienia to, co jest na ekranie, fokus klawiatury musi trafić w sensowne miejsce. W przeciwnym razie użytkownicy klawiatury i czytników ekranu zostają przy treści, której już nie ma, albo zaczynają od początku strony.

- Gdy otwiera się okno dialogowe, przenieś do niego fokus, zatrzymaj go tam, dopóki okno jest otwarte, i po zamknięciu przywróć go do kontrolki, która je otworzyła. Natywny element `<dialog>` z `showModal()` robi większość tej pracy.
- Po zmianie strony po stronie klienta przenieś fokus do głównego nagłówka nowej strony lub do `<main>` i zaktualizuj tytuł dokumentu.
- Jako pierwszy element przyjmujący fokus daj stronie łącze pomijające, prowadzące do głównej treści.
- Nie pozwól, aby przypięte nagłówki, banery czy przyciski czatu zasłaniały element z fokusem.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Usunąć projekt?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Anuluj</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
