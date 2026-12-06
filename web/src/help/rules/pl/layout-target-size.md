---
title: Spraw, aby kontrolki były wystarczająco duże lub miały wokół siebie odstęp
criteria: 2.5.8
---

## Co to oznacza

Małe kontrolki położone blisko siebie łatwo chybić i łatwo trafić przez pomyłkę. Kontrolka musi mieć co najmniej 24 na 24 piksele CSS albo wystarczająco dużo miejsca wokół siebie: koło o średnicy 24 pikseli CSS wyśrodkowane na niej nie może dotykać innej kontrolki ani koła innej małej kontrolki.

Własna reguła `target-size` silnika reguł mierzy kontrolki przyjmujące fokus, takie jak łącza i przyciski. Ta kontrola mierzy klikalne elementy, których silnik nie ocenia, na przykład elementy z obsługą kliknięcia lub kursorem w kształcie dłoni, które nie przyjmują fokusu, a każdy element oceniony przez silnik pozostawia jemu, więc żadna kontrolka nie jest liczona dwukrotnie. Nie zgłasza łączy w zdaniu, których rozmiar wyznacza wiersz tekstu, ani kontrolek z wystarczającym odstępem wokół.

Zgłasza błąd dla małej kontrolki, która ma rolę, obsługę kliknięcia lub indeks tabulacji. Do sprawdzenia pozostawia pole formularza rysowane przez samą przeglądarkę (wyjątek kryterium sukcesu dotyczący programu użytkownika), pole z etykietą, którą można kliknąć zamiast niego, oraz element rozpoznany jako klikalny tylko po kursorze w kształcie dłoni. Pozostałe wyjątki, czyli inna kontrolka na tej samej stronie, która robi to samo i jest wystarczająco duża, oraz rozmiar, który jest niezbędny, musi ocenić człowiek.

## Kogo to dotyczy

- Osoby z drżeniem rąk lub ograniczoną sprawnością manualną.
- Osoby korzystające z ekranu dotykowego, wskaźnika nagłownego lub innych urządzeń wskazujących.
- Każdego, kto korzysta z urządzenia w ruchu.

## Jak to naprawić

1. Spraw, aby przyciski z ikonami i inne małe kontrolki miały co najmniej 24 na 24 piksele CSS, na przykład za pomocą `min-width`, `min-height` lub dopełnienia (padding).
2. Zostaw odstęp między małymi kontrolkami, aby ich koła o średnicy 24 pikseli się nie stykały.
3. Używaj prawdziwych elementów `button` i `a` zamiast klikalnych elementów `div` lub `span`; działają one także z klawiaturą.
4. Spraw, aby etykieta pola wyboru lub przycisku opcji była częścią klikalnego obszaru, używając elementu `label`.

## Przykłady

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
