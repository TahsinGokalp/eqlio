---
title: Nadaj etykietę każdej liście rozwijanej
criteria: 4.1.2
---

## Co to oznacza

Element `<select>` nie ma dostępnej nazwy. Nie jest z nim powiązany żaden element `<label>` i nie ma `aria-label` ani `aria-labelledby`. Czytnik ekranu ogłasza pole kombi i wybraną opcję, ale nie mówi, czego dotyczy wybór.

Osoba widząca może odgadnąć przeznaczenie z pobliskiego tekstu lub pierwszej opcji, na przykład „Wybierz…”. Technologia wspomagająca nie tworzy takiego powiązania, a pierwsza opcja znika z widoku, gdy tylko zostanie wybrane coś innego.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą listę bez wyjaśnienia, do czego służy.
- Użytkowników sterowania głosem, którzy potrzebują widocznej etykiety do wypowiedzenia, aby wybrać pole.
- Osoby z niepełnosprawnością poznawczą, którym pomaga jasna, stale widoczna etykieta.
- Użytkowników myszy i ekranów dotykowych, którzy mogą kliknąć poprawny element `<label>`, aby przenieść fokus do pola.

## Jak to naprawić

1. Dodaj widoczny element `<label>` z atrybutem `for` odpowiadającym `id` elementu `<select>` albo umieść `<select>` wewnątrz `<label>`.
2. Jeśli w projekcie jest widoczny tekst pełniący rolę etykiety, na przykład nagłówek kolumny tabeli, wskaż go za pomocą `aria-labelledby`.
3. Używaj `aria-label` tylko wtedy, gdy naprawdę nie ma miejsca na widoczny tekst, i zadbaj, aby przeznaczenie było jasne z kontekstu.
4. Nie polegaj na opcji-podpowiedzi, takiej jak „Wybierz…”, ani na `title` jako jedynej etykiecie.
5. Utrzymuj tekst etykiety krótki i zgodny z tym, co widać, aby użytkownicy sterowania głosem mogli go wypowiedzieć.

Kontrola może stwierdzić, czy nazwa istnieje. Nie oceni, czy nazwa jest jasna; musi to ocenić człowiek.

## Przykłady

```html incorrect
<p>Kraj</p>
<select id="country">
  <option value="">Wybierz…</option>
  <option value="de">Niemcy</option>
</select>
```

```html correct
<label for="country">Kraj</label>
<select id="country">
  <option value="">Wybierz…</option>
  <option value="de">Niemcy</option>
</select>
```
