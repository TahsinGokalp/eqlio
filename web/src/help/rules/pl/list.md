---
title: Umieszczaj bezpośrednio w listach tylko elementy listy
criteria: 1.3.1
---

## Co to oznacza

Element `<ul>` lub `<ol>` ma bezpośredni element podrzędny, który nie jest elementem `<li>`. Listy mogą zawierać tylko elementy `<li>` oraz niewyświetlane elementy `<script>` i `<template>`. Wszystko inne, na przykład `<div>`, `<p>`, zwykły tekst albo `<li>`, którego rolę zmieniono za pomocą ARIA, psuje strukturę.

Czytniki ekranu ogłaszają listę wraz z liczbą elementów („lista, 5 elementów”) i pozwalają przechodzić od elementu do elementu. Gdy struktura jest zepsuta, liczba może być błędna, część treści może zostać pominięta lub odczytana poza listą, a przechodzenie między elementami przestaje działać zgodnie z oczekiwaniami.

Kontrola sprawdza tylko kod. Nie oceni, czy treść w ogóle powinna być listą, dlatego człowiek powinien potwierdzić, że struktura listy odpowiada temu, co jest pokazane.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy polegają na ogłaszaniu list i liczbie elementów, aby zrozumieć grupy powiązanych treści.
- Użytkowników monitorów brajlowskich, u których struktura listy kształtuje sposób prezentowania treści.
- Osoby korzystające z trybów czytania lub własnych arkuszy stylów, które zależą od poprawnego kodu.

## Jak to naprawić

1. Upewnij się, że każdy bezpośredni element podrzędny `<ul>` i `<ol>` jest elementem `<li>`.
2. Przenieś elementy opakowujące, takie jak `<div>`, do wnętrza `<li>` zamiast umieszczać je wokół niego.
3. Jeśli nagłówek lub uwaga dotyczy całej listy, umieść je przed listą, a nie w niej.
4. Nie zmieniaj roli elementu `<li>` ani samej listy za pomocą `role="presentation"` lub innej roli, chyba że celowo usuwasz znaczenie listy.
5. Jeśli framework wstawia elementy opakowujące wokół każdego elementu listy, skonfiguruj go tak, aby renderował `<li>` bezpośrednio albo umieszczał opakowanie wewnątrz elementu.
6. Jeśli treść nie jest naprawdę listą, użyj innych elementów zamiast wciskać ją w listę.

## Przykłady

```html incorrect
<ul>
  <h3>Godziny otwarcia</h3>
  <div><li>Od poniedziałku do piątku: 9:00–18:00</li></div>
  <li>Sobota: 10:00–14:00</li>
</ul>
```

```html correct
<h3>Godziny otwarcia</h3>
<ul>
  <li>Od poniedziałku do piątku: 9:00–18:00</li>
  <li>Sobota: 10:00–14:00</li>
</ul>
```
