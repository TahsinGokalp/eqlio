---
title: Spraw, aby łącza o tej samej nazwie prowadziły w to samo miejsce
criteria: 2.4.9
---

## Co to oznacza

Strona ma kilka łączy o tej samej dostępnej nazwie, które prowadzą w różne miejsca, albo łącza o tej samej nazwie, których cel jest różny. Poziom AAA wymaga, aby cel każdego łącza dało się poznać z samego tekstu łącza, bez otaczającego zdania, akapitu czy elementu listy.

Wielu użytkowników czytników ekranu porusza się po stronie, wyświetlając listę wszystkich jej łączy. Na takiej liście „Czytaj więcej”, „Szczegóły” czy „Kliknij tutaj” pojawiają się kilka razy bez kontekstu i nie wiadomo, którego łącza się potrzebuje.

Automatyczna kontrola porównuje łącza o tej samej nazwie i prosi o sprawdzenie tych, które prowadzą pod różne adresy. Czy dwa adresy wskazują naprawdę ten sam zasób i czy nazwa wystarczająco dobrze opisuje łącze, musi ocenić człowiek.

To jest kryterium sukcesu poziomu AAA. WCAG nie zaleca wymagania poziomu AAA jako ogólnej zasady dla całych witryn, a wyniki tej reguły nie zmieniają oceny.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nawigują za pomocą listy łączy lub przeskakują od łącza do łącza.
- Osoby korzystające ze sterowania głosem, które wypowiadają tekst łącza, aby za nim podążyć.
- Osoby z niepełnosprawnością poznawczą, którym pomaga tekst łącza zrozumiały sam w sobie.

## Jak to naprawić

1. Napisz tekst łącza, który mówi, dokąd prowadzi łącze lub co robi, na przykład „Więcej o zasadach zwrotów”.
2. Jeśli widoczny tekst musi pozostać krótki, dodaj brakujące słowa w samym łączu, na przykład jako tekst ukryty wizualnie wewnątrz łącza.
3. Łączom prowadzącym w to samo miejsce nadaj tę samą nazwę, a łączom prowadzącym w różne miejsca różne nazwy.
4. Unikaj samych ogólnych nazw, takich jak „Kliknij tutaj”, „Więcej” czy „Szczegóły”.

## Przykłady

```html incorrect
<h2>Zwroty</h2>
<p>Produkty można zwrócić w ciągu 30 dni. <a href="/returns">Czytaj więcej</a></p>
<h2>Dostawa</h2>
<p>Dostarczamy w ciągu dwóch dni roboczych. <a href="/delivery">Czytaj więcej</a></p>
```

```html correct
<h2>Zwroty</h2>
<p>Produkty można zwrócić w ciągu 30 dni. <a href="/returns">Więcej o zwrotach</a></p>
<h2>Dostawa</h2>
<p>Dostarczamy w ciągu dwóch dni roboczych. <a href="/delivery">Więcej o dostawie</a></p>
```
