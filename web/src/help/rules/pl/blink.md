---
title: Usuń migający tekst utworzony elementem blink
criteria: 2.2.2
---

## Co to oznacza

Strona używa elementu `<blink>`. Był to niestandardowy sposób, aby tekst na przemian pojawiał się i znikał, i nie jest częścią HTML. Nowoczesne przeglądarki już go nie animują, ale każda przeglądarka lub narzędzie, które nadal to robi, nie daje użytkownikom możliwości zatrzymania migania.

WCAG wymaga, aby wszystko, co miga, przewija się lub porusza automatycznie dłużej niż pięć sekund obok innej treści, można było wstrzymać, zatrzymać lub ukryć. `<blink>` nie oferuje takiej kontrolki. Nawet tam, gdzie nie miga, jest niepoprawnym kodem, który nie wnosi znaczenia i może dezorientować narzędzia przetwarzające stronę.

Automatyczna kontrola jedynie wykrywa ten element. Nie oceni, czy animacja CSS lub skrypt w innym miejscu nie sprawiają, że tekst miga w ten sam sposób; takich miejsc należy szukać ręcznie.

## Kogo to dotyczy

- Osoby z zaburzeniami uwagi lub niepełnosprawnościami poznawczymi, które ruchoma treść rozprasza i które mogą nie być w stanie skupić się na reszcie strony.
- Osoby słabowidzące lub mające trudności w czytaniu, które nie mogą przeczytać ciągle znikającego tekstu.
- Użytkowników programów powiększających, którzy mogą stracić orientację, gdy treść się zmienia.
- Osoby z nadwrażliwością na światło, dla których migająca treść może być uciążliwa.

## Jak to naprawić

1. Usuń element `<blink>` i zachowaj jego tekst w odpowiednim elemencie, takim jak `<strong>` lub `<span>`.
2. Jeśli trzeba zwrócić na coś uwagę, użyj statycznego wyróżnienia: pogrubienia, koloru o wystarczającym kontraście, ikony lub nagłówka.
3. Nie odtwarzaj tego efektu animacją CSS ani skryptem. Jeśli ruch jest naprawdę potrzebny, zatrzymaj go w ciągu pięciu sekund albo zapewnij widoczny przycisk wstrzymania.
4. W każdej pozostawionej animacji uwzględnij ustawienie `prefers-reduced-motion`.
5. Zadbaj, aby znaczenie nie opierało się wyłącznie na wyróżnieniu wizualnym; słowa takie jak „Ważne:” pomagają wszystkim.

## Przykłady

```html incorrect
<p><blink>Wyprzedaż kończy się dziś wieczorem!</blink></p>
```

```html correct
<p><strong>Wyprzedaż kończy się dziś wieczorem!</strong></p>
```
