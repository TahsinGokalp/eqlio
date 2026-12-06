---
title: Zadbaj, aby tekst wyraźnie odróżniał się od tła
criteria: 1.4.3
---

## Co to oznacza

Kolor tego tekstu i kolor za nim są do siebie zbyt zbliżone. WCAG mierzy tę różnicę jako współczynnik kontrastu, od 1:1 (brak różnicy) do 21:1 (czarny na białym). Zwykły tekst wymaga co najmniej 4,5:1. Duży tekst wymaga co najmniej 3:1; duży oznacza 24 piksele CSS lub więcej albo około 18,7 piksela lub więcej przy pogrubieniu.

Tekst poniżej tych wartości jest dla wielu osób trudny lub niemożliwy do odczytania, zwłaszcza na telefonie w słońcu lub na słabym ekranie.

Automatyczna kontrola oblicza współczynnik na podstawie obliczonych kolorów. Nie zawsze potrafi ustalić tło: tekst na obrazach, gradientach, półprzezroczystych warstwach lub pseudoelementach może zostać zgłoszony jako wymagający sprawdzenia, a nie jako jednoznacznie spełniony lub niespełniony. Takie miejsca należy ocenić wzrokowo za pomocą próbnika kolorów. Nieaktywne kontrolki, logotypy i tekst czysto dekoracyjny są wyłączone z wymagania.

## Kogo to dotyczy

- Osoby słabowidzące, które potrzebują wysokiego kontrastu, aby odróżniać litery.
- Osoby z zaburzeniami widzenia barw, dla których niektóre pary kolorów wyglądają na znacznie bardziej podobne niż dla innych.
- Osoby starsze, których wrażliwość na kontrast często maleje z wiekiem.
- Każdego, kto czyta w jasnym świetle albo na ciemnym lub słabej jakości ekranie.

## Jak to naprawić

1. Ustal kolor tekstu i rzeczywisty kolor tła za nim, z uwzględnieniem każdej nakładki.
2. Przyciemnij tekst lub rozjaśnij tło (albo odwrotnie w ciemnych motywach), aż współczynnik osiągnie 4,5:1, a dla dużego tekstu 3:1.
3. Sprawdź każdy stan: najechanie kursorem, fokus, odwiedzone łącza, teksty podpowiedzi w polach i komunikaty o błędach liczą się, gdy zawierają tekst.
4. W przypadku tekstu na obrazach dodaj za tekstem jednolite lub półprzezroczyste tło, zamiast polegać na fragmencie zdjęcia, który akurat jest ciemny.
5. Zaktualizuj tokeny kolorów w systemie projektowym, aby poprawka zadziałała wszędzie jednocześnie.
6. Celuj nieco powyżej minimum; zaokrąglanie i wygładzanie krawędzi mogą sprawić, że cienkie czcionki wyglądają jaśniej, niż wskazują liczby.

## Przykłady

```html incorrect
<p style="color: #999999; background: #ffffff;">Bezpłatny zwrot w ciągu 30 dni.</p>
<button style="color: #ffffff; background: #7fb2f0;">Dalej</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Bezpłatny zwrot w ciągu 30 dni.</p>
<button style="color: #ffffff; background: #1f5fae;">Dalej</button>
```
