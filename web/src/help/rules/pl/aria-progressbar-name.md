---
title: Nadaj nazwę każdemu paskowi postępu
criteria: 1.1.1
---

## Co to oznacza

Element z `role="progressbar"` nie ma dostępnej nazwy. Pasek postępu pokazuje, jak daleko zaawansowane jest zadanie, na przykład przesyłanie pliku, instalacja lub wieloetapowy formularz. Osoby widzące rozumieją go dzięki jego położeniu i tekstowi w pobliżu. Technologia wspomagająca może przekazać wartość, ale bez nazwy czytnik ekranu mówi tylko „pasek postępu, 45 procent”, a użytkownik nie wie, do którego zadania on należy.

Ma to największe znaczenie, gdy kilka rzeczy wczytuje się jednocześnie albo gdy pasek postępu pojawia się po jakimś działaniu i użytkownik musi wiedzieć, że jest z nim związany.

Kontrola wykrywa paski postępu bez nazwy. Nie oceni, czy nazwa jasno opisuje zadanie ani czy wartość jest aktualizowana w miarę postępu zadania.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą wartość procentową bez kontekstu.
- Użytkowników monitorów brajlowskich, którzy widzą tę samą wartość bez etykiety.
- Osoby z niepełnosprawnościami poznawczymi, które potrzebują jasnych etykiet, aby rozumieć, co dzieje się na stronie.

## Jak to naprawić

1. Jeśli istnieje widoczny tekst opisujący zadanie, nadaj mu `id` i wskaż go w pasku postępu za pomocą `aria-labelledby`.
2. Jeśli nie ma widocznego tekstu, dodaj `aria-label`, na przykład „Przesyłanie report.pdf”.
3. Rozważ natywny element `<progress>` z etykietą `<label for>`.
4. Aktualizuj `aria-valuenow` w miarę postępu zadania. Jeśli postępu nie da się zmierzyć, pomiń `aria-valuenow`, aby pasek był zgłaszany jako nieokreślony.
5. Użyj `aria-valuetext`, gdy sama liczba nie jest jasna, na przykład „Krok 2 z 4”.
6. Po zakończeniu zadania poinformuj o tym użytkownika, na przykład komunikatem o stanie, zamiast pozwolić, by pasek po cichu zniknął.

## Przykłady

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="Przesyłanie report.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
