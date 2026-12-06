---
title: Pokazuj, gdzie znajduje się fokus klawiatury
criteria: 2.4.7
---

## Co to oznacza

Gdy ktoś naciska klawisz Tab, element, który otrzymuje fokus, musi się widocznie zmienić, aby było widać, gdzie na stronie się jest. Podczas skanowania prawdziwa przeglądarka przechodzi przez stronę klawiszem Tab. Na każdym przystanku porównuje element i obszar wokół niego (8 pikseli z każdej strony) z fokusem i bez niego.

Kontrola zgłasza błąd, gdy na ekranie nic się nie zmienia, zwykle dlatego, że strona usuwa obrys przeglądarki za pomocą `outline: none` i nie wstawia nic w zamian. Zgłasza element do sprawdzenia, gdy zmiana jest bardzo mała albo gdy fokus trafia na element znajdujący się poza ekranem lub bez rozmiaru, na przykład na łącza zamkniętego menu, które jest tylko przesunięte poza widok.

Kontrola może stwierdzić, że coś się zmieniło, ale nie to, czy zmianę łatwo zauważyć. Cienka, blada linia może przejść kontrolę, a mimo to być trudna do dostrzeżenia. Obejrzyj zgłoszone elementy samodzielnie i przejdź przez stronę klawiszem Tab, aby zobaczyć, dokąd trafia fokus.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy nie wiedzą, które łącze lub który przycisk zaraz aktywują.
- Osoby słabowidzące lub z trudnościami z uwagą, które potrzebują wyraźnego, mocnego wskaźnika fokusu, aby nie zgubić miejsca.
- Osoby korzystające z przełączników lub sterowania głosem razem z klawiaturą.

## Jak to naprawić

1. Nadaj każdemu elementowi przyjmującemu fokus widoczny styl fokusu, na przykład za pomocą `:focus-visible`.
2. Użyj obrysu z niewielkim odsunięciem od elementu, w kolorze o wystarczającym kontraście zarówno względem elementu, jak i tła.
3. Nigdy nie ustawiaj `outline: none` ani `outline: 0` bez zamiennika, który jest co najmniej tak samo dobrze widoczny.
4. Ukrywaj łącza zamkniętych menu i paneli za pomocą `display: none`, `visibility: hidden` lub atrybutu `inert`, aby fokus nie trafiał na coś, czego nie widać.
5. Przejdź przez stronę klawiszem Tab i sprawdź, czy zawsze widać, gdzie jest fokus.

## Przykłady

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Produkty</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Produkty</a>
  <a href="/contact">Kontakt</a>
</nav>
```
