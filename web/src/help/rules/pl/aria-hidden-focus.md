---
title: Wyłącz ukrytą treść z kolejności fokusu klawiatury
criteria: 4.1.2
---

## Co to oznacza

Element oznaczony `aria-hidden="true"` nadal może otrzymać fokus klawiatury, ponieważ sam przyjmuje fokus albo zawiera łącza, przyciski, pola formularza lub elementy z `tabindex` równym zero lub większym. `aria-hidden` usuwa treść z tego, co zgłasza technologia wspomagająca, ale nie powstrzymuje przeglądarki przed przeniesieniem tam fokusu.

W efekcie w kolejności tabulacji powstaje „widmowy” przystanek. Użytkownik czytnika ekranu naciska Tab i trafia na coś, co jest ogłaszane bez nazwy i roli albo wcale. Nie wie, co ma fokus ani co się stanie po naciśnięciu Enter.

Zwykle wynika to z menu umieszczonych poza ekranem, karuzel ukrywających nieaktywne slajdy lub zduplikowanej treści ukrytej przed czytnikami ekranu, której jednak nie wyłączono z fokusu.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy trafiają na nieme lub pozbawione znaczenia przystanki fokusu.
- Słabowidzących użytkowników klawiatury, którzy mogą stracić orientację, gdy fokus trafia na treść ukrytą lub znajdującą się poza ekranem.
- Użytkowników sterowania głosem, którzy mogą nie być w stanie wskazać elementu z fokusem.

## Jak to naprawić

1. Ustal, czy treść powinna być ukryta przed wszystkimi. Jeśli nie ma być teraz widoczna, ukryj ją całkowicie atrybutem `hidden` lub przez `display: none`; wtedy `aria-hidden` w ogóle nie jest potrzebny.
2. Jeśli treść pozostaje widoczna, ale ma być pomijana, wyłącz z fokusu wszystko w jej wnętrzu: dodaj `tabindex="-1"` do łączy i własnych kontrolek oraz `disabled` do pól formularza albo użyj atrybutu `inert` na kontenerze.
3. Jeśli treść ma być używana, usuń zamiast tego `aria-hidden`.
4. Pamiętaj o cofnięciu tych zmian, gdy treść znów stanie się aktywna, na przykład po otwarciu menu lub gdy slajd stanie się bieżący.
5. Kontrola wykrywa treść przyjmującą fokus w ukrytych obszarach; przejdź po stronie klawiszem Tab, aby potwierdzić, że fokus nigdy nie znika.

## Przykłady

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Strona główna</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Strona główna</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Poprzedni slajd</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Poprzedni slajd</button>
</div>
```
