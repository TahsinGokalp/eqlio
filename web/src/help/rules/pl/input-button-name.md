---
title: Nadaj przyciskom typu input etykietę tekstową
criteria: 4.1.2
---

## Co to oznacza

Element `<input>` typu `button`, `submit` lub `reset` nie ma dostępnej nazwy. W przypadku tych przycisków widoczna etykieta pochodzi z atrybutu `value`. Pole `type="button"` bez `value` albo z pustą wartością wygląda jak pusty przycisk, a technologia wspomagająca ogłasza tylko „przycisk”, bez informacji, co on robi.

Pola typu submit i reset dostają od przeglądarki domyślną etykietę („Wyślij”, „Resetuj”), gdy brakuje `value`, więc zwykle przechodzą kontrolę. Reguła zgłasza je jednak, gdy jawnie ustawiono `value=""`, co usuwa tę domyślną etykietę.

Kontrola może stwierdzić, czy nazwa istnieje. Nie oceni, czy „OK” albo „Dalej” jest wystarczająco jasne w kontekście; etykietę trzeba przeczytać razem z formularzem, do którego należy.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy słyszą „przycisk” bez wskazówki, co się stanie.
- Użytkowników sterowania głosem, którzy potrzebują nazwy do wypowiedzenia, aby nacisnąć przycisk.
- Osoby widzące, które przy braku `value` widzą pustą lub niejasną kontrolkę.
- Osoby z niepełnosprawnością poznawczą, które polegają na jasnych, konkretnych etykietach.

## Jak to naprawić

1. Dodaj atrybut `value`, który mówi, co robi przycisk: `value="Szukaj"`, `value="Dodaj do koszyka"`.
2. Wybieraj konkretny czasownik zamiast ogólnego; „Wyślij wiadomość” jest jaśniejsze niż „Zatwierdź”.
3. Jeśli potrzebujesz ikony lub bardziej złożonej treści, użyj zamiast tego elementu `<button>`, który może zawierać tekst i obrazy.
4. Używaj `aria-label` tylko wtedy, gdy nie da się nadać przyciskowi widocznego tekstu, i dbaj o jego zgodność z pokazywaną ikoną.
5. Usuń `value=""` z pól typu submit i reset, chyba że zastąpisz je prawdziwym tekstem.
6. W miarę możliwości unikaj `type="reset"`; łatwo go nacisnąć przypadkiem, a usuwa on dane wpisane przez użytkownika.

## Przykłady

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Zastosuj filtry" onclick="applyFilters()">
<input type="submit" value="Wyślij wiadomość">
```
