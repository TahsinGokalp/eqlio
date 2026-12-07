---
title: Nadaj każdej ramce tytuł, który odróżnia ją od pozostałych
criteria: 4.1.2
---

## Co to oznacza

Dwa lub więcej elementów `<iframe>` lub `<frame>` na stronie ma tę samą dostępną nazwę, zwykle ten sam atrybut `title`. Czytniki ekranu potrafią wyświetlić listę wszystkich ramek na stronie i pozwalają przeskoczyć bezpośrednio do jednej z nich. Gdy kilka pozycji tej listy brzmi tak samo, na przykład trzy razy „Treść osadzona”, trzeba wejść do każdej z nich, aby dowiedzieć się, co zawiera.

Nazwa ramki działa jak tabliczka na drzwiach. Pomaga tylko wtedy, gdy tabliczki na różnych drzwiach są różne. Kontrola porównuje nazwy i oznacza dokładne powtórzenia. Nie oceni, czy dwie różne nazwy nie są nadal zbyt ogólne, aby je odróżnić, na przykład „Wideo” i „Odtwarzacz wideo”; to wymaga oceny człowieka.

Jeśli dwie ramki naprawdę wczytują tę samą treść, nadanie im tej samej nazwy może być poprawne. W takim przypadku warto się zastanowić, czy obie ramki w ogóle muszą być na stronie.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy przeglądają listę ramek lub przechodzą od ramki do ramki.
- Użytkowników sterowania głosem, którzy mogą wypowiedzieć nazwę ramki, aby przenieść do niej fokus.
- Osoby z niepełnosprawnościami poznawczymi, którym pomagają jasne, różne etykiety dla każdego obszaru strony.

## Jak to naprawić

1. Znajdź ramki o tej samej nazwie i ustal, co faktycznie zawiera każda z nich.
2. Przeredaguj każdy `title` tak, aby opisywał tę konkretną ramkę: „Mapa naszego biura w Berlinie” i „Mapa naszego biura w Monachium” zamiast dwa razy „Mapa”.
3. Tytuły powinny być krótkie, a słowo odróżniające powinno stać na początku, aby różnicę było słychać od razu.
4. Jeśli ramki są generowane z szablonu, przekazuj do niego konkretny temat zamiast stałego tekstu.
5. Jeśli występuje również `aria-label` lub `aria-labelledby`, pamiętaj, że ma on pierwszeństwo przed `title`; ta nazwa również musi być unikalna.

## Przykłady

```html incorrect
<iframe src="https://video.example/v/123" title="Wideo"></iframe>
<iframe src="https://video.example/v/456" title="Wideo"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Wideo: zakładanie konta"></iframe>
<iframe src="https://video.example/v/456" title="Wideo: zapraszanie zespołu"></iframe>
```
