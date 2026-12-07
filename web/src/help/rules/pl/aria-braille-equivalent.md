---
title: Łącz etykiety brajlowskie ze zwykłym odpowiednikiem tekstowym
criteria: 4.1.2
---

## Co to oznacza

Element używa `aria-braillelabel` lub `aria-brailleroledescription` bez zwykłego atrybutu, któremu ma towarzyszyć. Te atrybuty brajlowskie pozwalają autorom podać krótszą lub specjalnie sformatowaną wersję nazwy albo opisu roli dla monitorów brajlowskich. Mają być uzupełnieniem, nigdy jedynym źródłem tej informacji.

Pary są następujące:

- `aria-braillelabel` ma sens tylko w elemencie, który ma już dostępną nazwę, pochodzącą z jego treści, z `<label>`, `aria-label` lub `aria-labelledby`.
- `aria-brailleroledescription` ma sens tylko razem z `aria-roledescription`.

Gdy brakuje zwykłej wersji, synteza mowy i większość innych narzędzi nie mają czego ogłosić, podobnie jak monitory brajlowskie, które nie obsługują nowszych atrybutów. Tekst dotarłby tylko do niewielkiej grupy użytkowników, a dla wszystkich pozostałych kontrolka nie ma nazwy.

## Kogo to dotyczy

- Użytkowników czytników ekranu korzystających z mowy, którzy nie słyszą nazwy ani własnego opisu roli.
- Użytkowników brajla, których monitor lub czytnik ekranu nie obsługuje jeszcze atrybutów brajlowskich.
- Użytkowników sterowania głosem, którzy potrzebują nazwy, aby ją wypowiedzieć.

## Jak to naprawić

1. Przy każdym `aria-braillelabel` najpierw upewnij się, że element ma właściwą dostępną nazwę. Dodaj widoczny tekst, `<label>`, `aria-label` lub `aria-labelledby`.
2. Przy każdym `aria-brailleroledescription` dodaj `aria-roledescription` z pełnym brzmieniem.
3. Zastanów się, czy atrybut brajlowski jest w ogóle potrzebny. Zwykle zwykła nazwa dobrze działa w brajlu, a wersję brajlowską warto zachować dla prawdziwych skrótów lub symboli, których oczekują użytkownicy brajla.
4. Wersja brajlowska powinna mieć to samo znaczenie co zwykła; ma być krótszą formą, a nie inną informacją.
5. Kontrola potwierdza, że zwykły odpowiednik istnieje. Nie oceni, czy tekst brajlowski jest sensownym skrótem, dlatego w miarę możliwości należy dać go do sprawdzenia osobie czytającej brajl.

## Przykłady

```html incorrect
<button type="button" aria-braillelabel="wyśl">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="sld">Wyniki kwartalne</article>
```

```html correct
<button type="button" aria-label="Wyślij" aria-braillelabel="wyśl">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="slajd" aria-brailleroledescription="sld">Wyniki kwartalne</article>
```
