---
title: Spraw, aby lang i xml:lang wskazywały ten sam język
criteria: 3.1.1
---

## Co to oznacza

Element `<html>` ma zarówno atrybut `lang`, jak i `xml:lang`, a wskazują one różne języki podstawowe, na przykład `lang="pl"` i `xml:lang="fr"`. Atrybut `xml:lang` jest pozostałością po XHTML. Niektóre narzędzia odczytują jeden atrybut, a inne drugi, więc niezgodność oznacza, że różne oprogramowanie może traktować stronę jako napisaną w różnych językach.

Dla czytnika ekranu może to oznaczać, że strona zostanie odczytana niewłaściwym głosem i z niewłaściwą wymową. Dla narzędzia do tłumaczenia lub wyszukiwarki może to oznaczać przyjęcie niewłaściwego języka źródłowego. Problemem jest sama sprzeczność: nie da się wiarygodnie przewidzieć, która wartość przeważy.

Kontrola porównuje tylko podstawowe podtagi języka. `lang="en-US"` z `xml:lang="en-GB"` nie jest zgłaszane, ponieważ w obu przypadkach chodzi o angielski. Nadal trzeba jednak sprawdzić, czy wskazany zgodnie język jest tym, w którym strona jest napisana.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć tekst odczytany według reguł niewłaściwego języka.
- Osoby korzystające z syntezy mowy lub narzędzi do czytania na głos.
- Użytkowników monitorów brajlowskich, ponieważ wynik w brajlu zależy od języka.
- Osoby korzystające z automatycznego tłumaczenia.

## Jak to naprawić

1. Ustal, w jakim języku strona jest rzeczywiście napisana.
2. Ustaw oba atrybuty na ten język albo po prostu usuń `xml:lang`. Strony udostępniane jako zwykły HTML go nie potrzebują.
3. Jeśli strona jest udostępniana jako XHTML (`application/xhtml+xml`), zachowaj oba atrybuty i nadaj im tę samą wartość.
4. Sprawdź, skąd pochodzą obie wartości. Często jedna jest wpisana na stałe w szablonie, a druga wynika z ustawienia języka witryny; spraw, aby obie korzystały z tego samego ustawienia.
5. Sprawdź inne elementy strony, które mają oba atrybuty, ponieważ ta sama niezgodność może wystąpić i tam.

## Przykłady

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
