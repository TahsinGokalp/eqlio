---
title: Odróżniaj łącza w tekście czymś więcej niż kolorem
criteria: 1.4.1
---

## Co to oznacza

Łącze znajduje się w akapicie lub innym bloku tekstu, a od otaczających słów odróżnia je wyłącznie kolor. Nie ma podkreślenia, pogrubienia, obramowania ani innej wskazówki wizualnej. Osoby, które nie rozróżniają tych dwóch kolorów, widzą zwykłe zdanie i nie mają jak się dowiedzieć, że jego część jest klikalna.

Sam kolor może wystarczyć tylko wtedy, gdy kontrast między kolorem łącza a kolorem tekstu głównego wynosi co najmniej 3:1, a łącze po najechaniu kursorem lub przy fokusie dostaje wskazówkę niezależną od koloru, na przykład podkreślenie. Większość kolorów łączy dobranych tak, by wyglądały subtelnie, nie osiąga takiego kontrastu.

Kontrola porównuje kolory i szuka typowych wskazówek wizualnych. Nie zawsze widzi każdą technikę stylowania, na przykład obrazy tła lub pseudoelementy, dlatego czasem człowiek musi potwierdzić, czy zgłoszone łącze rzeczywiście trudno zauważyć.

## Kogo to dotyczy

- Osoby z zaburzeniami widzenia barw, które mogą nie dostrzegać różnicy odcienia.
- Osoby słabowidzące oraz każdego, kto czyta na ciemnym lub odbijającym światło ekranie.
- Osoby starsze, u których postrzeganie kontrastu jest często osłabione.
- Osoby z niepełnosprawnością poznawczą, którym pomagają jasne, znajome style łączy.

## Jak to naprawić

1. Podkreślaj łącza w tekście ciągłym. To najprostsza i najszerzej rozumiana wskazówka.
2. Jeśli projekt musi unikać podkreśleń, użyj innej widocznej różnicy niezależnej od koloru, na przykład pogrubienia razem z kontrastem 3:1 względem tekstu głównego, oraz podkreślenia lub obrysu po najechaniu kursorem i przy fokusie.
3. Nie usuwaj podkreślenia za pomocą `text-decoration: none`, nie wstawiając w jego miejsce innej wskazówki.
4. Sprawdź także kolory odwiedzonych łączy; wymagają tego samego.
5. Ta reguła nie obejmuje łączy stojących osobno, takich jak menu nawigacyjne czy przyciski, ponieważ ich położenie już pokazuje, że są interaktywne.

## Przykłady

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
