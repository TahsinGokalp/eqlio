---
title: Używaj poprawnego kodu języka w elemencie html
criteria: 3.1.1
---

## Co to oznacza

Element `<html>` ma atrybut `lang`, ale jego wartość nie jest rozpoznawalnym znacznikiem języka. Częste przyczyny to pełna nazwa języka (`lang="english"`), kod kraju użyty jak kod języka (`lang="uk"` dla angielskiego, co w rzeczywistości oznacza ukraiński), podkreślenie zamiast łącznika (`lang="en_US"`) albo wartość tymczasowa pozostawiona z szablonu.

Przeglądarki i czytniki ekranu odczytują tę wartość, aby wybrać głos, zasady wymowy i słowniki. Jeśli nie potrafią jej zrozumieć, ignorują ją i używają ustawienia domyślnego, co ma taki sam skutek jak brak atrybutu. Wartość poprawna, ale błędna, na przykład `uk`, jest jeszcze gorsza: tekst jest odczytywany według zasad innego języka.

Kontrola sprawdza, czy podznacznik języka głównego jest znanym kodem. Nie oceni, czy ten kod odpowiada językowi tekstu, więc nadal należy potwierdzić, że treść i wartość są zgodne.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą stronę niewłaściwym głosem lub z niewłaściwym akcentem.
- Osoby korzystające z narzędzi do czytania na głos jako wsparcia w czytaniu.
- Użytkowników brajla, których wyjście brajlowskie zależy od wybranych tabel językowych.
- Osoby korzystające z automatycznego tłumaczenia, które może błędnie rozpoznać język źródłowy.

## Jak to naprawić

1. Zastąp wartość poprawnym znacznikiem języka. Pierwsza część to dwu- lub trzyliterowy kod języka: `en`, `tr`, `de`, `fr`, `ja`.
2. Jeśli dodajesz region, oddziel go łącznikiem, a nie podkreśleniem: `en-US`, `de-AT`, `pt-BR`.
3. Nie używaj kodów krajów zamiast kodów języków. Na przykład użyj `sv` dla szwedzkiego (nie `se`), `da` dla duńskiego (nie `dk`) i `en` dla angielskiego (nie `uk` ani `gb`).
4. Jeśli wartość pochodzi z ustawienia serwera lub frameworka, popraw ją u źródła, aby każda strona otrzymała poprawiony znacznik.
5. Sprawdź te same zasady w atrybutach `lang` innych elementów na stronie.

## Przykłady

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
