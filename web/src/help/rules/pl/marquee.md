---
title: Zastąp przewijany tekst marquee treścią statyczną
criteria: 2.2.2
---

## Co to oznacza

Strona używa elementu `<marquee>`. Sprawia on, że tekst lub obrazy samoczynnie przesuwają się po ekranie, i nie oferuje użytkownikowi żadnego wbudowanego sposobu na wstrzymanie, zatrzymanie lub ukrycie ruchu. Element jest przestarzały w HTML, a przeglądarki obsługują go niespójnie.

Poruszającą się treść trudno czytać i trudno ją zignorować. Osoby czytające wolno mogą całkowicie przeoczyć stale przewijany tekst, a ruch odciąga uwagę od reszty strony. Treść, która porusza się dłużej niż pięć sekund obok innej treści, wymaga sposobu, by użytkownik mógł ją wstrzymać, zatrzymać lub ukryć, a `<marquee>` go nie ma.

Kontrola wykrywa sam element. Nie wykrywa innych rodzajów poruszającej się treści, takich jak animacje CSS czy paski informacyjne sterowane skryptem; te musi sprawdzić człowiek pod kątem tego samego wymagania.

## Kogo to dotyczy

- Osoby z zaburzeniami uwagi lub niepełnosprawnością poznawczą, którym trudno skupić się na reszcie strony, gdy coś ciągle się porusza.
- Osoby słabowidzące lub z trudnościami w czytaniu, w tym z dysleksją, które nie nadążają z czytaniem poruszającego się tekstu.
- Użytkowników programów powiększających, którzy widzą tylko część ekranu i tracą przewijany tekst, gdy znika z widoku.
- Osoby z zaburzeniami błędnika, u których ruch może wywoływać dyskomfort.

## Jak to naprawić

1. Usuń element `<marquee>` i pokaż jego treść jako zwykły, statyczny tekst.
2. Jeśli treść jest listą wiadomości lub ogłoszeń, pokaż ją jako krótką listę albo pokazuj po jednym elemencie i pozwól przechodzić między nimi za pomocą przycisków.
3. Jeśli ruch musi pozostać, zbuduj go za pomocą CSS lub skryptu i zapewnij widoczną kontrolkę wstrzymania lub zatrzymania, która działa z klawiaturą.
4. Respektuj zapytanie o media `prefers-reduced-motion`, wyłączając animację dla osób, które proszą o mniej ruchu.
5. Upewnij się, że cały komunikat jest dostępny bez czekania, aż się przewinie.

## Przykłady

```html incorrect
<marquee>Nasze biura są w poniedziałek zamknięte z powodu prac konserwacyjnych.</marquee>
```

```html correct
<p class="notice">Nasze biura są w poniedziałek zamknięte z powodu prac konserwacyjnych.</p>
```
