---
title: Zapewnij tekstowi wyższy kontrast z tłem
criteria: 1.4.6
---

## Co to oznacza

Kolor tego tekstu i kolor za nim nie różnią się wystarczająco dla poziomu AAA. Poziom AA wymaga współczynnika kontrastu co najmniej 4,5:1 dla zwykłego tekstu i 3:1 dla dużego tekstu; poziom AAA wymaga co najmniej 7:1 dla zwykłego tekstu i 4,5:1 dla dużego tekstu. Duży tekst to 24 piksele CSS lub więcej albo około 18,7 piksela lub więcej przy pogrubieniu.

Tekst spełniający poziom AA, ale nie AAA, jest czytelny dla wielu osób, lecz trudniejszy do odczytania dla osób o niższej wrażliwości na kontrast, na przykład dla wielu osób słabowidzących.

Automatyczna kontrola oblicza współczynnik na podstawie obliczonych kolorów. Nie zawsze potrafi ustalić tło: tekst na obrazach, gradientach, półprzezroczystych warstwach lub pseudoelementach może zostać zgłoszony jako wymagający sprawdzenia, a nie jako spełniony lub niespełniony. Takie miejsca należy ocenić wzrokowo za pomocą próbnika kolorów. Nieaktywne kontrolki, logotypy i tekst czysto dekoracyjny są wyłączone z wymagania.

To kryterium sukcesu poziomu AAA. WCAG nie zaleca wymagania poziomu AAA jako ogólnej zasady dla całych witryn, a wyniki tej reguły nie zmieniają oceny.

## Kogo to dotyczy

- Osoby słabowidzące, które potrzebują wysokiego kontrastu, aby odróżniać litery.
- Osoby z zaburzeniami widzenia barw, dla których niektóre pary kolorów są do siebie bardziej podobne niż dla innych.
- Osoby starsze, których wrażliwość na kontrast często maleje z wiekiem.
- Każdego, kto czyta w jasnym świetle albo na ciemnym lub słabej jakości ekranie.

## Jak to naprawić

1. Ustal kolor tekstu i rzeczywisty kolor tła za nim, z uwzględnieniem każdej nałożonej warstwy.
2. Przyciemnij tekst lub rozjaśnij tło (albo odwrotnie w ciemnych motywach), aż współczynnik osiągnie 7:1, a dla dużego tekstu 4,5:1.
3. Sprawdź każdy stan: najechanie kursorem, fokus, odwiedzone łącza, teksty podpowiedzi w polach i komunikaty o błędach również się liczą, gdy zawierają tekst.
4. W przypadku tekstu na obrazach dodaj za tekstem jednolite lub półprzezroczyste tło.
5. Zaktualizuj zmienne kolorów w systemie projektowym, aby poprawka zadziałała wszędzie jednocześnie.

## Przykłady

```html incorrect
<p style="color: #767676; background: #ffffff;">Bezpłatny zwrot w ciągu 30 dni.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Bezpłatny zwrot w ciągu 30 dni.</p>
```
