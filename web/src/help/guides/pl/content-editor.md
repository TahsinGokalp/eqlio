---
title: Dostępność dla redaktorów treści
summary: Nagłówki, alternatywy tekstowe, tekst łączy, tabele, prosty język oraz publikowanie dokumentów i wideo.
---

Dostępny szablon nadal można wypełnić treścią, która wyklucza ludzi: obrazem bez alternatywy tekstowej, łączem „kliknij tutaj”, tabelą zbudowaną ze spacji, wideo bez napisów rozszerzonych. Redaktorzy podejmują takie decyzje codziennie, zwykle w edytorze systemu zarządzania treścią, a nie w kodzie. Ten przewodnik opisuje, co sprawdzić przed publikacją. Przykłady pokazują HTML, który tworzy edytor; w większości edytorów te same wybory to przyciski i pola. Każda sekcja prowadzi do reguł, które to sprawdzają, i do kryteriów sukcesu, na których się opierają.

## Nadaj stronie strukturę za pomocą tytułu i nagłówków

Użytkownicy czytników ekranu przechodzą od nagłówka do nagłówka, aby się zorientować, tak jak osoby widzące przebiegają stronę wzrokiem. Nagłówki pomagają tylko wtedy, gdy są prawdziwymi nagłówkami, a nie pogrubionym tekstem, i gdy ich poziomy oddają strukturę. Tytuł strony, widoczny na karcie przeglądarki, jest ogłaszany jako pierwszy.

- Nadaj każdej stronie unikalny tytuł, który zaczyna się od tego, co jest dla niej specyficzne: „Godziny otwarcia – Biblioteka Miejska”.
- Użyj jednego nagłówka pierwszego poziomu dla tematu strony, a potem nagłówków drugiego poziomu dla jej sekcji, bez pomijania poziomów.
- Wybieraj poziom nagłówka według jego miejsca w strukturze, a nie według tego, jak duży się wydaje.

```html incorrect
<title>Strona</title>
<p><b>Godziny otwarcia</b></p>
<h4>Święta</h4>
```

```html correct
<title>Godziny otwarcia – Biblioteka Miejska</title>
<h1>Godziny otwarcia</h1>
<h2>Święta</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Pisz alternatywy tekstowe dla obrazów

Alternatywa tekstowa zastępuje obraz osobom, które go nie widzą. Napisz, co obraz mówi czytelnikowi w tym miejscu, w jednym zdaniu lub krócej; to samo zdjęcie może wymagać innego tekstu na różnych stronach. Obraz, który tylko dekoruje, dostaje pustą alternatywę, więc czytniki ekranu go pomijają.

- Nie zaczynaj od „Obraz przedstawiający”; czytniki ekranu same mówią, że to obraz.
- Dla obrazu, który jest łączem, napisz, dokąd prowadzi łącze.
- Dla wykresu lub infografiki podaj krótką alternatywę, a pełne informacje umieść w tekście lub tabeli obok.
- Nie umieszczaj tekstu w obrazach; jeśli to konieczne, powtórz cały ten tekst w alternatywie.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Dwunastu członków zespołu wsparcia przed nowym biurem">
<img src="sales-chart.png" alt="Sprzedaż rosła w każdym kwartale 2026 roku; dane są w tabeli poniżej.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Niech tekst łącza mówi, dokąd ono prowadzi

Wiele osób przegląda łącza strony jako listę, bez otaczającego je tekstu. „Kliknij tutaj”, „Czytaj więcej” i gołe adresy brzmią na takiej liście tak samo. Sam tekst łącza albo tekst łącza razem z jego zdaniem musi mówić, dokąd łącze prowadzi.

- Umieść w łączu słowa, które mówią, czym jest cel.
- Podaj format i rozmiar pliku do pobrania: „Raport roczny (PDF, 2 MB)”.
- Łącza do tego samego celu opisuj tym samym tekstem, a łącza do różnych celów różnym tekstem.

```html incorrect
<p>Nasz raport roczny jest gotowy. <a href="/report.pdf">Kliknij tutaj</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Pobierz <a href="/report.pdf">raport roczny 2026 (PDF, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Wniosek o kartę biblioteczną</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Używaj tabel do danych, z komórkami nagłówka

Czytnik ekranu odczytuje tabelę danych komórka po komórce i ogłasza nagłówek każdej kolumny i każdego wiersza, o ile tabela ma prawdziwe komórki nagłówka. Używaj tabel tylko do danych, nigdy do ustawiania tekstu obok siebie, i utrzymuj je w prostej formie.

- Oznacz pierwszy wiersz, a także pierwszą kolumnę, jeśli nazywa wiersze, jako komórki nagłówka.
- Nadaj tabeli podpis albo umieść tuż przed nią nagłówek, który mówi, co pokazuje.
- Unikaj scalonych komórek i pustych wierszy używanych jako odstęp; złożoną tabelę podziel na kilka prostych.

```html incorrect
<table>
  <tr><td><b>Dzień</b></td><td><b>Godziny</b></td></tr>
  <tr><td>Poniedziałek</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Godziny otwarcia</caption>
  <tr><th scope="col">Dzień</th><th scope="col">Godziny</th></tr>
  <tr><th scope="row">Poniedziałek</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Pisz prosto i oznaczaj język

Jasny tekst pomaga wszystkim, a niektórym osobom bardziej niż innym: osobom z niepełnosprawnością poznawczą lub trudnościami w uczeniu się, osobom czytającym w drugim języku, osobom, którym się spieszy. Czytniki ekranu muszą też znać język tekstu, aby poprawnie go wymawiać.

- Najważniejsze informacje podawaj na początku; używaj krótkich zdań i codziennych słów.
- Wyjaśniaj skróty i terminy techniczne przy pierwszym użyciu.
- Dziel długi tekst nagłówkami i listami.
- Gdy fragment jest w innym języku niż strona, oznacz jego język; większość edytorów ma do tego ustawienie.

```html incorrect
<p>Wnioski winny być składane po uprzednim otrzymaniu przez BOK wymaganej dokumentacji.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Wyślij wniosek, gdy Biuro Obsługi Klienta prześle Ci formularze.</p>
<p>Nasze motto: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Starannie publikuj dokumenty i wideo

PDF lub wideo jest częścią strony i wymaga takiej samej staranności. Zeskanowany PDF to tylko obraz tekstu; wideo bez napisów rozszerzonych wyklucza każdego, kto nie może go usłyszeć.

- Wybieraj stronę internetową zamiast dokumentu. Gdy publikujesz PDF, eksportuj go jako otagowany PDF ze źródła, które ma nagłówki, tytuł, język i alternatywy tekstowe.
- Do każdego wideo z mową dodaj napisy rozszerzone, które zostały zredagowane, a nie tylko utworzone automatycznie, a do nagrań audio transkrypcję.
- Opisz w samym wideo albo w audiodeskrypcji to, co jest pokazane, a nie zostało powiedziane.
- Nie pozwalaj, aby dźwięk lub wideo samo zaczynało grać z włączonym dźwiękiem.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.pl.vtt" srclang="pl" label="Polski">
</video>
<p><a href="welcome-transcript.html">Transkrypcja filmu powitalnego</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
