---
title: Zastąp przestarzałe role ARIA aktualnymi
criteria: 4.1.2
---

## Co to oznacza

Element używa wartości `role`, którą specyfikacje ARIA uznały za przestarzałą. Przestarzałe role są nadal wymienione ze względu na zgodność wsteczną, ale autorzy nie powinni ich używać, a przeglądarki i technologia wspomagająca mogą przestać je obsługiwać lub nigdy nie obsługiwały ich dobrze. Przykładami są `directory` oraz role publikacji cyfrowych `doc-biblioentry` i `doc-endnote`.

Przestarzała rola może zostać ogłoszona jako coś niejasnego albo pominięta, tak że element jest traktowany, jakby nie miał roli. W obu przypadkach struktura zamierzona przez autora, na przykład lista pozycji, nie jest przekazywana w niezawodny sposób.

Kontrola rozpoznaje role, które są przestarzałe w znanych jej specyfikacjach. Rola może stać się przestarzała w późniejszej wersji, dlatego przy tworzeniu nowych komponentów warto sprawdzić aktualną specyfikację.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą nie usłyszeć, że zestaw pozycji jest listą, ani ile ma pozycji.
- Użytkowników monitorów brajlowskich, którzy tracą te same wskazówki dotyczące struktury.
- Osoby, które poruszają się według typu elementu, na przykład przeskakując od listy do listy.

## Jak to naprawić

1. Zamiast `role="directory"` użyj zwykłej listy: `<ul>` lub `<ol>` z elementami `<li>`, albo `role="list"` i `role="listitem"`, jeśli nie można użyć elementów natywnych.
2. W przypadku przypisów `doc-endnote` usuń rolę z każdego przypisu i umieść przypisy jako elementy listy w liście wewnątrz kontenera oznaczonego `role="doc-endnotes"`.
3. W przypadku pozycji `doc-biblioentry` postąp tak samo wewnątrz kontenera oznaczonego `role="doc-bibliography"`: elementy listy wewnątrz listy.
4. Jeśli rola została dodana tylko jako zaczep dla stylów lub skryptów, użyj zamiast niej klasy lub atrybutu data.
5. Sprawdź wynik czytnikiem ekranu, aby upewnić się, że lista i liczba jej pozycji są ogłaszane.

## Przykłady

```html incorrect
<ul role="directory">
  <li><a href="#intro">Wprowadzenie</a></li>
  <li><a href="#setup">Konfiguracja</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Wprowadzenie</a></li>
  <li><a href="#setup">Konfiguracja</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Dane z ankiety z 2024 roku.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Dane z ankiety z 2024 roku.</li>
  </ol>
</section>
```
