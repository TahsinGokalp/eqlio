---
title: Nadaj nazwę każdemu własnemu przełącznikowi, polu wyboru i przyciskowi opcji
criteria: 4.1.2
---

## Co to oznacza

Element zbudowany jako własna kontrolka typu włącz/wyłącz nie ma dostępnej nazwy. Kontrola obejmuje elementy z rolami `checkbox`, `switch`, `radio`, `menuitemcheckbox` i `menuitemradio`. Technologia wspomagająca może ogłosić typ kontrolki i to, czy jest włączona, ale nie to, co włącza lub wyłącza.

Natywne `<input type="checkbox">` i `<input type="radio">` otrzymują nazwę z `<label>`. Element `<div>` lub `<span>` z rolą ARIA nie może używać `<label for>`, więc nazwa musi pochodzić z jego własnego tekstu, `aria-label` lub `aria-labelledby`. Gdy żadnego z nich nie ma, użytkownik słyszy coś w rodzaju „przełącznik, wyłączony” i nic więcej.

Automatyczna kontrola wykrywa kontrolki zupełnie pozbawione nazwy. Nie oceni, czy istniejąca nazwa dobrze opisuje ustawienie; musi ją przeczytać człowiek.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie wiedzą, którą opcję zmieniają.
- Użytkowników sterowania głosem, którzy nie mają nazwy do wypowiedzenia, aby obsłużyć kontrolkę.
- Osoby z niepełnosprawnościami poznawczymi, które polegają na jasnych etykietach przy ustawieniach i korzystają na tym, że widoczna etykieta jest powiązana z kontrolką.

## Jak to naprawić

1. Tam, gdzie to możliwe, użyj natywnego `<input type="checkbox">` lub `<input type="radio">` z `<label>`. Od razu otrzymuje on nazwę, obsługę klawiatury i stan.
2. W przypadku własnej kontrolki umieść tekst etykiety wewnątrz elementu albo wskaż za pomocą `aria-labelledby` `id` widocznej etykiety obok niej.
3. Używaj `aria-label` tylko wtedy, gdy nie ma widocznego tekstu, do którego można się odwołać, i zachowaj brzmienie zgodne z tym, co widzą osoby widzące.
4. W grupie przycisków opcji nadaj nazwę każdej opcji, a także całej grupie, na przykład za pomocą `role="radiogroup"` i `aria-labelledby` wskazującego pytanie.
5. Sprawdź, czy nazwa opisuje ustawienie („Powiadomienia e-mail”), a nie stan („Włączone”); stan pochodzi z `aria-checked`.

## Przykłady

```html incorrect
<span>Tryb ciemny</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Tryb ciemny</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Pokaż siatkę</li>
```
