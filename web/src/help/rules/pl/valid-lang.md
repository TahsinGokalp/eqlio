---
title: Używaj prawidłowych kodów języka dla części strony
criteria: 3.1.2
---

## Co to oznacza

Element wewnątrz strony ma atrybut `lang`, którego wartość nie jest rozpoznawanym kodem języka, na przykład `lang="english"`, `lang="fr_FR"` lub wymyślony kod. Atrybut `lang` mówi oprogramowaniu, w jakim języku jest dany fragment.

Czytniki ekranu używają go, aby przełączyć się na właściwy głos i wymowę. Przy nieprawidłowym kodzie czytają dalej w głównym języku strony, więc francuski cytat odczytany według reguł polskich może być trudny lub niemożliwy do zrozumienia. Przeglądarki używają języka także do dzielenia wyrazów, sprawdzania pisowni i tłumaczenia.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą fragmenty w obcych językach z błędną wymową.
- Użytkowników brajla, których monitor może stosować niewłaściwe reguły skrótów.
- Osoby korzystające z narzędzi do tłumaczenia lub syntezy mowy.
- Osoby, dla których czytelność zależy od poprawnego dzielenia wyrazów i doboru czcionki.

## Jak to naprawić

1. Zastąp wartość prawidłowym znacznikiem języka: dwu- lub trzyliterowym kodem języka, takim jak `fr`, `de` lub `tr`.
2. Jeśli potrzebny jest region, dodaj go po łączniku, na przykład `en-GB` lub `pt-BR`. Użyj łącznika, a nie podkreślenia.
3. Usuń puste lub pozbawione znaczenia atrybuty `lang` zamiast zgadywać.
4. Oznaczaj tylko fragmenty, które naprawdę są w innym języku. Nazwy własne i słowa przyjęte do głównego języka zwykle nie potrzebują własnego `lang`.
5. Upewnij się, że element `<html>` także ma prawidłowy `lang`; sprawdza to osobna reguła.

Kontrola potwierdza, że kod jest prawidłowy. Nie oceni, czy odpowiada on rzeczywistemu językowi tekstu, dlatego powinien to sprawdzić człowiek.

## Przykłady

```html incorrect
<p>Jak mówią w Paryżu, <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Jak mówią w Paryżu, <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
