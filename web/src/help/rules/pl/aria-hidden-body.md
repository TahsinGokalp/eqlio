---
title: Nie ukrywaj całej strony przed technologią wspomagającą
criteria: 1.3.1, 4.1.2
---

## Co to oznacza

Element `<body>` ma `aria-hidden="true"`. Ten atrybut usuwa element i całą jego zawartość z drzewa dostępności, więc w elemencie body ukrywa całą stronę. Osoby widzące nadal wszystko widzą i mogą ze wszystkiego korzystać, ale czytnik ekranu nie znajduje niczego do odczytania albo zachowuje się nieprzewidywalnie, gdy użytkownik przechodzi klawiszem Tab do kontrolek, które według atrybutu nie istnieją.

Często dzieje się to przypadkiem. Skrypty okien dialogowych i menu czasem ustawiają `aria-hidden` na tle, aby zatrzymać użytkowników czytników ekranu w otwartym oknie dialogowym, a błąd lub okno umieszczone bezpośrednio w body mogą sprawić, że ukryte zostanie samo body. Czasem atrybut pozostaje po zamknięciu okna.

Kontrola wykrywa atrybut na body w chwili testowania strony. Jeśli pojawia się on tylko w pewnych stanach, należy przetestować również te stany.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą otrzymać pustą stronę lub żadnej treści.
- Użytkowników monitorów brajlowskich, z tego samego powodu.
- Użytkowników sterowania głosem, których narzędzia mogą nie znaleźć żadnych łączy ani przycisków do aktywowania.

## Jak to naprawić

1. Usuń `aria-hidden` z `<body>`. Nie ma tam dla niego poprawnego zastosowania.
2. Jeśli dodaje go skrypt, znajdź ten kod (często bibliotekę okien modalnych, szuflad lub menu) i zmień go tak, aby dotyczył treści za oknem dialogowym, a nie body.
3. Aby utrzymać fokus i odczyt wewnątrz otwartego okna modalnego, rozważ atrybut `inert` na treści strony poza oknem dialogowym albo natywny `<dialog>` otwierany przez `showModal()`, który załatwia to automatycznie.
4. Umieszczaj okna dialogowe poza kontenerem głównej treści, aby ten kontener można było ukryć lub uczynić nieaktywnym bez wpływu na okno.
5. Upewnij się, że wszystko, co dodajesz przy otwarciu okna dialogowego, jest usuwane przy jego zamknięciu.

## Przykłady

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Zaloguj się">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Zaloguj się">…</div>
</body>
```
