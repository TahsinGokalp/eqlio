---
title: Używaj atrybutów ARIA tylko tam, gdzie pozwala na to rola elementu
criteria: 4.1.2
---

## Co to oznacza

Niektóre atrybuty ARIA są dozwolone w elemencie tylko pod pewnymi warunkami. Ta reguła sprawdza dwa częste przypadki:

- Natywne pole wyboru, `<input type="checkbox">`, ma wartość `aria-checked` niezgodną z jego rzeczywistym stanem zaznaczenia. Przeglądarka już informuje, czy pole jest zaznaczone, więc `aria-checked` niczego nie dodaje, a gdy jest nieaktualny, przekazuje technologii wspomagającej sprzeczne informacje.
- Wiersz tabeli (`<tr>`) w zwykłej tabeli używa atrybutów, które należą tylko do wierszy siatki drzewa, takich jak `aria-expanded`, `aria-level`, `aria-posinset` czy `aria-setsize`. Wierszy zwykłej tabeli nie można rozwijać ani zagnieżdżać, więc te atrybuty nie są w nich obsługiwane.

W obu przypadkach czytnik ekranu może ogłosić niewłaściwy stan albo zignorować atrybut, przez co informacja, którą autor chciał przekazać, nigdy nie dociera.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy mogą usłyszeć „niezaznaczone” przy zaznaczonym polu albo nie dowiedzieć się, że wiersz można rozwinąć.
- Użytkowników monitorów brajlowskich, do których dociera ten sam błędny lub brakujący stan.
- Użytkowników sterowania głosem, których narzędzia opisują kontrolki na podstawie tych samych informacji.

## Jak to naprawić

1. W natywnych polach wyboru usuń `aria-checked` i pozwól, aby stan przekazywał atrybut i właściwość `checked`. Dla stanu „częściowo zaznaczone” ustaw zamiast tego właściwość `indeterminate` elementu w skrypcie.
2. Jeśli z jakiegoś powodu `aria-checked` musi zostać, zadbaj, aby skrypt aktualizował go przy każdej zmianie pola, tak by oba stany nigdy się nie różniły. Usunięcie go jest prostsze i bezpieczniejsze.
3. W przypadku wierszy tabeli, które się rozwijają, zwijają lub zagnieżdżają, ustal, czy tabela naprawdę jest siatką drzewa. Jeśli tak, ustaw `role="treegrid"` w elemencie `<table>` i zapewnij obsługę klawiatury, której wymaga siatka drzewa.
4. Jeśli tabela jest zwykłą tabelą danych, usuń z jej wierszy atrybuty przeznaczone dla drzew, a kontrolkę pokazywania i ukrywania udostępnij jako przycisk w komórce, z `aria-expanded` na tym przycisku.
5. Kontrola zgłasza niezgodność; człowiek nadal musi potwierdzić, że pozostały stan odpowiada temu, co widać na ekranie.

## Przykłady

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Chcę otrzymywać newsletter</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Chcę otrzymywać newsletter</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Faktury 2025</td><td>12 plików</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Faktury 2025</button></td>
    <td>12 plików</td>
  </tr>
</table>
```
