---
title: Nadaj każdej ramce nazwę opisującą jej treść
criteria: 4.1.2
---

## Co to oznacza

Element `<iframe>` lub `<frame>` nie ma dostępnej nazwy. Nie ma atrybutu `title` albo `title` jest pusty, a brakuje też `aria-label` i `aria-labelledby`. Gdy czytnik ekranu dociera do ramki, może ogłosić tylko „ramka” albo odczytać adres osadzonej strony, co rzadko pomaga.

Ramki często zawierają ważną treść: filmy, mapy, formularze płatności, okna czatu, reklamy. Nazwa pozwala zdecydować, czy wejść do ramki, czy ją pominąć, i odnaleźć ją ponownie na liście ramek strony.

Kontrola wykrywa, czy nazwa istnieje. Nie oceni, czy nazwa ma sens; `title` o treści „iframe” lub „frame1” przechodzi kontrolę, ale nikomu nie pomaga, dlatego nazwy powinien przeczytać człowiek.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą nazwę ramki, gdy do niej docierają lub gdy wyświetlają listę ramek na stronie.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, gdy chcą przejść do ramki.
- Użytkowników monitorów brajlowskich, na których ramka bez nazwy wyświetla się jako sama rola.

## Jak to naprawić

1. Dodaj atrybut `title` do każdego elementu `<iframe>` i `<frame>`.
2. Opisz w kilku słowach, co ramka zawiera lub do czego służy: „Mapa z lokalizacją sklepu”, „Formularz płatności kartą”, „Film z prezentacją produktu”.
3. Unikaj samych ogólnych słów, takich jak „iframe”, „osadzenie” czy „treść”.
4. Jeśli ramka jest dekoracyjna lub czysto techniczna (na przykład ukryta ramka śledząca), ukryj ją przed wszystkimi za pomocą `hidden` lub `display: none` i nie umieszczaj w niej treści przyjmującej fokus, zamiast zostawiać ją bez nazwy.
5. Jeśli widoczny nagłówek już opisuje osadzoną treść, można wskazać go za pomocą `aria-labelledby` zamiast powtarzać tekst w `title`.
6. Jeśli na stronie jest kilka ramek, zadbaj, aby nazwy były unikalne.

## Przykłady

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Mapa z naszym sklepem przy ulicy Portowej"></iframe>
```
