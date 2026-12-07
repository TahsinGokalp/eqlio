---
title: Pozwól użytkownikom klawiatury dotrzeć do treści wewnątrz ramek
criteria: 2.1.1
---

## Co to oznacza

Element `<iframe>` lub `<frame>` ma `tabindex="-1"`, ale dokument w jego wnętrzu zawiera łącza, przyciski, pola formularza lub inne elementy przyjmujące fokus. Ujemny `tabindex` w ramce usuwa ją z kolejności tabulacji, a w kilku przeglądarkach oznacza to również, że klawisz Tab nigdy nie przenosi fokusu do osadzonego dokumentu. Ze wszystkich interaktywnych elementów w jej wnętrzu można wtedy korzystać tylko za pomocą myszy lub dotyku.

Autorzy często dodają `tabindex="-1"`, aby osadzona treść nie „przejmowała” fokusu, albo dlatego, że zakładają, iż ramka jest dekoracyjna. Jeśli ramka zawiera cokolwiek, co można obsługiwać, na przykład odtwarzacz wideo, mapę, formularz płatności lub widżet czatu, takie założenie odcina użytkowników klawiatury.

Kontrola może zajrzeć tylko do ramek, których treść wolno jej odczytać. Ramka wczytana z innego źródła może zostać pominięta, więc nadal należy przejść klawiszem Tab przez treści osadzone przez podmioty zewnętrzne.

## Kogo to dotyczy

- Osoby korzystające wyłącznie z klawiatury, w tym wiele osób z niepełnosprawnościami ruchowymi lub drżeniem rąk.
- Użytkowników czytników ekranu, którzy poruszają się po stronie klawiaturą i mogą nigdy nie usłyszeć kontrolek ramki.
- Osoby korzystające z przełączników lub innych urządzeń wejściowych działających jak klawiatura.
- Zaawansowanych użytkowników, którzy po prostu wolą klawiaturę i tracą dostęp do części strony.

## Jak to naprawić

1. Usuń `tabindex="-1"` z ramki, jeśli jej treść zawiera cokolwiek, co przyjmuje fokus. Ramki same uczestniczą w kolejności tabulacji; rzadko w ogóle potrzebują `tabindex`.
2. Jeśli ramka naprawdę powinna być ukryta przed wszystkimi, ukryj ją całkowicie atrybutem `hidden` lub przez `display: none`, zamiast tylko usuwać ją z kolejności tabulacji.
3. Jeśli osadzona treść jest czysto dekoracyjna i nie ma kontrolek, upewnij się, że dokument w ramce również nie zawiera elementów przyjmujących fokus, tak by ramki nie trzeba było pomijać.
4. Po zmianie przejdź po stronie klawiszem Tab i potwierdź, że fokus wchodzi do ramki, przechodzi przez jej kontrolki w sensownej kolejności i z niej wychodzi.
5. W przypadku treści osadzanych przez podmioty zewnętrzne sprawdź ustawienia dostawcy; niektórzy oferują opcję, która zachowuje dostęp do kontrolek z klawiatury.

## Przykłady

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Zarezerwuj stolik"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Zarezerwuj stolik"></iframe>
```
