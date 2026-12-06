---
title: Nadaj nazwę własnym polom wprowadzania
criteria: 4.1.2
---

## Co to oznacza

Element z rolą pola wprowadzania nie ma dostępnej nazwy. Chodzi o role `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` i `textbox`. Są to własne pola, zwykle zbudowane z elementów `<div>` i skryptu, więc nie mogą używać `<label for>` tak jak natywne kontrolki formularza. Ich nazwa musi pochodzić z `aria-label`, `aria-labelledby` lub `title`.

Pole bez nazwy jest ogłaszane tylko przez swoją rolę, na przykład „edycja tekstu” lub „suwak”. Użytkownik nie wie, co wpisać lub wybrać. Tekst podpowiedzi wyświetlany w polu (placeholder) ani pobliski nagłówek się nie liczą, chyba że są powiązane z polem w kodzie.

Kontrola wykrywa pola zupełnie pozbawione nazwy. Nie oceni, czy nazwa jest trafna i czy odpowiada widocznej etykiecie; to musi sprawdzić człowiek.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy trafiają na pole, nie wiedząc, do czego służy.
- Użytkowników sterowania głosem, którzy zwykle aktywują pole, wypowiadając jego widoczną etykietę; działa to tylko wtedy, gdy etykieta jest też nazwą pola.
- Osoby z niepełnosprawnościami poznawczymi, które korzystają z narzędzi odczytujących etykiety na głos lub upraszczających formularze.

## Jak to naprawić

1. Rozważ użycie elementu natywnego: `<input>`, `<select>` lub `<textarea>` z `<label>` zaspokaja większość potrzeb i od razu zapewnia obsługę klawiatury.
2. Jeśli pozostajesz przy własnym polu, nadaj mu widoczną etykietę i powiąż ją za pomocą `aria-labelledby`, wskazując `id` etykiety.
3. Jeśli nie ma miejsca na widoczną etykietę, użyj `aria-label`, ale zadbaj, aby cel pola był nadal jasny dla osób widzących, na przykład dzięki ikonie i jej podpowiedzi.
4. Nazwa powinna odpowiadać tekstowi widocznej etykiety lub przynajmniej od niego się zaczynać, aby działały polecenia głosowe.
5. Nie polegaj wyłącznie na `aria-placeholder` ani na tekście podpowiedzi w polu; to wskazówka, a nie nazwa.

## Przykłady

```html incorrect
<p>Uwagi do dostawy</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Uwagi do dostawy</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Głośność"></div>
```
