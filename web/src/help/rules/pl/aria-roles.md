---
title: Używaj tylko poprawnych wartości ról ARIA
criteria: 4.1.2
---

## Co to oznacza

Element ma atrybut `role`, którego wartość nie jest prawdziwą, użyteczną rolą ARIA. Może to być literówka (`navgation`), wymyślona wartość (`nav`, `card`, `tooltip-trigger`) albo rola abstrakcyjna. Role abstrakcyjne, takie jak `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` i `composite`, służą tylko do uporządkowania specyfikacji; autorzy nie mogą ich nadawać elementom.

Przeglądarki ignorują nierozpoznane wartości ról. Jeśli żadna z wartości atrybutu nie jest poprawna, element wraca do swojej natywnej roli, a w przypadku `<div>` lub `<span>` do braku znaczącej roli. Autor prawdopodobnie chciał uzyskać punkt orientacyjny, widżet lub inną strukturę, a użytkownicy technologii wspomagającej nigdy jej nie otrzymują.

Kontrola potwierdza, że każda wartość roli jest poprawną rolą, która nie jest abstrakcyjna. Nie oceni, czy wybrana rola jest właściwa dla elementu, więc to nadal wymaga oceny.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy tracą punkty orientacyjne do nawigacji lub słyszą kontrolki bez zamierzonej roli.
- Użytkowników monitorów brajlowskich, do których nie docierają te same informacje.
- Użytkowników sterowania głosem, których polecenia zależą od tego, jakim rodzajem kontrolki jest element.

## Jak to naprawić

1. Sprawdź pisownię z listą ról w specyfikacji ARIA. Wartości ról pisze się małymi literami.
2. Zastąp wymyślone lub abstrakcyjne wartości konkretną potrzebną rolą, na przykład `navigation`, `button` lub `tabpanel`.
3. Jeszcze lepiej użyj elementu natywnego, który ma już tę rolę: `<nav>`, `<button>`, `<main>`, `<header>` i tak dalej.
4. Jeśli wartość służyła tylko jako zaczep dla stylów lub skryptów, przenieś ją do klasy lub atrybutu data.
5. Jeśli podajesz kilka ról jako warianty zapasowe, upewnij się, że przynajmniej pierwsza jest poprawna i szeroko obsługiwana.

## Przykłady

```html incorrect
<div role="nav">
  <a href="/">Strona główna</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Komentarz"></div>
```

```html correct
<nav>
  <a href="/">Strona główna</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Komentarz"></div>
```
