---
title: Zastąp mapy odnośników po stronie serwera prawdziwymi łączami
criteria: 2.1.1
---

## Co to oznacza

Obraz wewnątrz łącza ma atrybut `ismap`. To mapa odnośników po stronie serwera: gdy ktoś kliknie obraz, przeglądarka wysyła współrzędne kliknięcia do serwera, który decyduje, dokąd przejść.

Ponieważ cel zależy od tego, gdzie trafi wskaźnik myszy, do obszarów obrazu nie da się dotrzeć ani ich wybrać za pomocą klawiatury. Technologia wspomagająca również nie może wymienić obszarów, ponieważ strona nie mówi, czym one są ani dokąd prowadzą.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy mogą przejść tylko za łączem jako całością, bez wyboru obszaru.
- Użytkowników czytników ekranu, którzy nie wiedzą, że obszary istnieją.
- Użytkowników sterowania głosem i przełączników, którzy nie mogą wskazać dokładnego położenia.
- Osoby z drżeniem rąk lub ograniczoną precyzją ruchów, którym trudno trafić w małe obszary kliknięcia.

## Jak to naprawić

1. Usuń atrybut `ismap` i łącze, które od niego zależy.
2. Zastąp go mapą odnośników po stronie klienta: elementem `<map>` z jednym elementem `<area>` na każdy obszar, każdy z `href` i `alt` nazywającym cel. Połącz ją z obrazem za pomocą `usemap`.
3. Jeszcze lepiej zaoferuj wybór jako zwykłą listę łączy obok obrazu albo zbuduj obraz z oddzielnych elementów z łączami. To działa na każdym urządzeniu.
4. Nadaj samemu obrazowi alternatywę tekstową, która opisuje, co przedstawia.

Kontrola wykrywa atrybut `ismap`. Nie sprawdza, czy łącza zastępcze obejmują każdy cel, który oferowała dawna mapa, dlatego porównaj je ręcznie.

## Przykłady

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Regiony sprzedaży" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Regiony sprzedaży" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Region północny">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Region południowy">
</map>
```
