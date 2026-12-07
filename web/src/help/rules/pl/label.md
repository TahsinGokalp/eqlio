---
title: Nadaj każdemu polu formularza etykietę
criteria: 4.1.2
---

## Co to oznacza

Pole formularza, takie jak `<input>`, `<select>` lub `<textarea>`, nie ma dostępnej nazwy. Nic nie mówi technologii wspomagającej, do czego służy pole: nie jest powiązane z elementem `<label>`, nie ma `aria-label` ani `aria-labelledby` i nie ma `title`. Czytnik ekranu mówi wtedy tylko „pole edycji” albo „pole kombi”, a użytkownik musi zgadywać, co wpisać.

Tekst przykładowy w polu (`placeholder`) nie jest niezawodnym zamiennikiem. Znika, gdy tylko użytkownik zacznie pisać, często ma niski kontrast i nie jest konsekwentnie traktowany jako etykieta przez przeglądarki i technologie wspomagające.

Kontrola może stwierdzić, czy pole ma nazwę. Nie oceni, czy nazwa jest jasna i czy odpowiada temu, o co pole naprawdę pyta; etykiety trzeba przeczytać w kontekście.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie widzą pobliskiego tekstu i polegają na nazwie pola.
- Użytkowników sterowania głosem, którzy wypowiadają etykietę pola, aby do niego przejść.
- Osoby z niepełnosprawnością poznawczą lub zaburzeniami pamięci, które potrzebują etykiety widocznej podczas pisania.
- Osoby z niepełnosprawnością ruchową, którym pomaga klikalny element `<label>` powiększający obszar celu.

## Jak to naprawić

1. Dodaj do każdego pola widoczny element `<label>` i powiąż go z polem za pomocą `for` i pasującego `id` albo umieść pole wewnątrz `<label>`.
2. Spraw, aby tekst etykiety opisywał, co należy wpisać: „Adres e-mail”, „Data urodzenia”.
3. Jeśli widoczna etykieta naprawdę nie mieści się w projekcie, na przykład przy pojedynczym polu wyszukiwania obok przycisku „Szukaj”, użyj `aria-label` albo wskaż istniejący tekst za pomocą `aria-labelledby`.
4. Nie polegaj wyłącznie na `placeholder`. Możesz go zostawić dla przykładowej wartości, ale dodaj też prawdziwą etykietę.
5. W grupie przycisków opcji lub pól wyboru nadaj etykietę każdej opcji i umieść grupę w elemencie `<fieldset>` z `<legend>`.
6. Pola ukryte (`type="hidden"`) nie potrzebują etykiet.

## Przykłady

```html incorrect
<p>E-mail</p>
<input type="email" name="email" placeholder="ty@example.com">
```

```html correct
<label for="email">E-mail</label>
<input type="email" id="email" name="email" placeholder="ty@example.com">
```
