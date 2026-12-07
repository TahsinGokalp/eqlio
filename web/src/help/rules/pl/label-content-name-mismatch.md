---
title: Umieść widoczną etykietę w dostępnej nazwie kontrolki
criteria: 2.5.3
---

## Co to oznacza

Łącze, przycisk lub inna kontrolka pokazuje tekst na ekranie, ale jej dostępna nazwa tego tekstu nie zawiera. Zwykle dzieje się tak, gdy `aria-label` lub `aria-labelledby` zastępuje widoczne słowa czymś innym. Na przykład przycisk ma na ekranie napis „Wyślij”, ale ma `aria-label="Zatwierdź formularz"`.

Użytkownicy rozpoznawania mowy aktywują kontrolki, wypowiadając to, co widzą: „kliknij Wyślij”. Jeśli „Wyślij” nie jest częścią nazwy, polecenie nie działa albo oprogramowanie musi sięgnąć po wolniejsze metody, takie jak numerowane nakładki. Użytkownicy czytników ekranu, którzy widzą ekran, także się gubią, gdy słyszą coś innego niż to, co jest pokazane.

Kontrola porównuje widoczny tekst z dostępną nazwą i zgłasza przypadki, w których w nazwie brakuje widocznego tekstu. Nie zawsze poradzi sobie z ikonami, skrótami czy symbolami, które wymawia się inaczej, dlatego przypadki graniczne musi ocenić człowiek.

## Kogo to dotyczy

- Osoby sterujące komputerem głosem, często z powodu niepełnosprawności ruchowej lub urazów przeciążeniowych.
- Użytkowników czytników ekranu z częściowo zachowanym wzrokiem, którzy słyszą jedną etykietę, a widzą inną.
- Osoby z niepełnosprawnością poznawczą, dla których niezgodne etykiety są dodatkowym źródłem dezorientacji.

## Jak to naprawić

1. Spraw, aby dostępna nazwa zaczynała się od widocznego tekstu, słowo w słowo. „Wyślij” może stać się „Wyślij wiadomość”, ale nie „Zatwierdź”.
2. Jeśli potrzebny jest dodatkowy kontekst, dodaj go po widocznych słowach albo umieść go obok nich jako tekst ukryty wizualnie, zamiast nadpisywać całą nazwę.
3. Usuń `aria-label`, gdy sam widoczny tekst jest już dobrą nazwą; element weźmie wtedy nazwę ze swojej treści.
4. Zachowaj tę samą kolejność słów i pisownię. Interpunkcja i wielkość liter nie mają dużego znaczenia, ale zmiana słów już tak.
5. Tekst, który jest tylko ikoną lub symbolem, traktuj osobno; reguła dotyczy głównie prawdziwych słów pokazanych na ekranie.

## Przykłady

```html incorrect
<button aria-label="Zatwierdź formularz">Wyślij</button>
<a href="/news" aria-label="Najnowsze informacje">Czytaj więcej wiadomości</a>
```

```html correct
<button>Wyślij</button>
<a href="/news" aria-label="Czytaj więcej wiadomości o nowych wersjach produktów">Czytaj więcej wiadomości</a>
```
