---
title: Pozwól treści zmieścić się na wąskim ekranie bez przewijania w bok
criteria: 1.4.10
---

## Co to oznacza

Osoby, które powiększają stronę w przeglądarce na komputerze do 400 %, widzą ją w obszarze wyświetlania o szerokości zaledwie 320 pikseli CSS, czyli szerokości małego telefonu. Treść musi się wtedy dopasować do jednej kolumny przewijanej tylko w górę i w dół. Jeśli trzeba przewijać w bok, aby przeczytać każdy wiersz, albo część treści jest ucięta przy krawędzi, ze strony trudno lub nie da się korzystać.

Podczas skanowania prawdziwa przeglądarka zwęża stronę do 320 pikseli CSS. Kontrola zgłasza błąd dla każdego elementu, który wychodzi poza bok ekranu, wskazując element najbardziej zewnętrzny. Tabele danych, kod, mapy, wideo, ramki i inna treść, która wymaga dwóch wymiarów, mogą się przewijać w bok, na co pozwala kryterium sukcesu, i nie są zgłaszane. Kontrola zgłasza też tekst, który przy tej szerokości zostaje nowo ucięty przez pole z ukrytym nadmiarem.

Niektóre wyniki pozostają do sprawdzenia: obraz lub rysunek szerszy niż ekran, część strony przewijana w bok we własnym polu, pole ucinające treść ułożoną w poziomie, na przykład karuzelę, tekst skrócony wielokropkiem oraz tekst, który nowo nachodzi na inny tekst. Mogą być zamierzone albo wymagać dwóch wymiarów; decyduje człowiek. Kontrola sprawdza stronę w stanie po wczytaniu; menu, okna dialogowe i inne stany trzeba sprawdzić ręcznie.

## Kogo to dotyczy

- Osoby słabowidzące, które powiększają stronę, aby ją czytać.
- Osoby korzystające z telefonu lub wąskiego okna przeglądarki.
- Osoby z trudnościami w czytaniu lub z uwagą, które gubią miejsce, gdy przy każdym wierszu przewijają w tę i z powrotem.

## Jak to naprawić

1. Używaj elastycznych układów (flexbox, grid) i względnych szerokości zamiast stałych szerokości w pikselach.
2. Pozwól obrazom i multimediom się zmniejszać za pomocą `max-width: 100%` i `height: auto`.
3. Używaj zapytań o media, aby przy wąskich szerokościach układać kolumny, paski narzędzi i nawigację jedno pod drugim.
4. Pozwól długim słowom i adresom się łamać za pomocą `overflow-wrap: anywhere`.
5. Umieszczaj szerokie tabele danych i kod w kontenerze, który sam przewija się w bok, tak aby reszta strony się nie przewijała.
6. Powiększ stronę do 400 % w przeglądarce o szerokości 1280 pikseli i sprawdź, czy nic nie wymaga przewijania w bok.

## Przykłady

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
