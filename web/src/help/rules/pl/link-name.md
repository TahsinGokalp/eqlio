---
title: Nadaj każdemu łączu tekst, który mówi, dokąd prowadzi
criteria: 2.4.4, 4.1.2
---

## Co to oznacza

Łącze nie ma dostępnej nazwy. Może zawierać tylko obraz bez tekstu `alt`, ikonę z fontu ikon lub SVG bez etykiety albo w ogóle nic. Czytnik ekranu ogłasza wtedy „łącze” i być może adres, a użytkownik nie ma jak się dowiedzieć, dokąd ono prowadzi.

Łącza są jednym z głównych sposobów poruszania się po witrynie. Użytkownicy czytników ekranu często wyświetlają listę wszystkich łączy na stronie i wybierają z niej jedno, dlatego nazwa każdego łącza musi mieć sens, najlepiej nawet poza kontekstem.

Kontrola może znaleźć łącza zupełnie bez nazwy. Nie oceni, czy nazwa taka jak „Kliknij tutaj” czy „Więcej” jest wystarczająco jasna; takie łącza przechodzą kontrolę, ale powinien je sprawdzić człowiek, zwłaszcza gdy kilka łączy na stronie ma ten sam niejasny tekst.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy po dotarciu do łącza nie słyszą nic przydatnego.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, aby przejść za łączem.
- Słabowidzących użytkowników klawiatury, którzy mogą powiększać ekran i widzieć tylko część kontekstu wokół łącza.
- Osoby z niepełnosprawnością poznawczą, którym pomaga tekst łącza jasno określający cel.

## Jak to naprawić

1. Umieść opisowy tekst wewnątrz elementu `<a>`: „Pobierz raport roczny 2024” zamiast „Pobierz”.
2. W łączu graficznym nadaj elementowi `<img>` atrybut `alt`, który opisuje cel lub czynność.
3. W łączu z ikoną dodaj wewnątrz łącza tekst ukryty wizualnie albo `aria-label` w elemencie `<a>`, a samą ikonę ukryj za pomocą `aria-hidden="true"`.
4. Unikaj kilku łączy o tym samym tekście prowadzących w różne miejsca. Spraw, aby każde było konkretne, albo dodaj kontekst, który jest częścią nazwy.
5. Usuń puste elementy `<a>` pozostałe po szablonach lub kotwicach.
6. Upewnij się, że łącze ma `href`; element `<a>` bez niego w ogóle nie jest łączem.

## Przykłady

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Twoje konto"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Biblioteka nad Jeziorem – strona główna"></a>
```
