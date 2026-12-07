---
title: Umieść w każdej podpowiedzi czytelny tekst
criteria: 4.1.2
---

## Co to oznacza

Element z `role="tooltip"` nie ma dostępnej nazwy. Podpowiedź istnieje tylko po to, aby zawierać krótki tekst, więc gdy jest pusta albo jej treść jest ukryta przed technologią wspomagającą, dodatkowa informacja, którą miała przekazać, nigdy nie dociera do użytkowników czytników ekranu.

Podpowiedzi są często wypełniane przez skrypt tuż przed pojawieniem się albo zawierają tylko ikonę. Jeśli kontrola zostanie uruchomiona, gdy podpowiedź jest pusta, albo tekst znajduje się w miejscu niedostępnym dla technologii wspomagającej, zgłasza ten problem.

Kontrola wykrywa, że podpowiedź nie ma nazwy. Nie oceni, czy kontrolka otwierająca podpowiedź rzeczywiście się do niej odwołuje ani czy tekst jest pomocny; to należy sprawdzić ręcznie.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy nie otrzymują wskazówek, skrótów klawiaturowych ani instrukcji do pól, które osoby widzące widzą po najechaniu kursorem.
- Użytkowników klawiatury, którzy polegają na technologii wspomagającej odczytującej podpowiedź, gdy kontrolka otrzymuje fokus.
- Osoby z niepełnosprawnościami poznawczymi, którym pomaga dodatkowe wyjaśnienie, gdy jest zarówno widoczne, jak i ogłaszane.

## Jak to naprawić

1. Umieść tekst podpowiedzi wewnątrz elementu z `role="tooltip"`. Zwykła treść tekstowa jest najpewniejszym źródłem nazwy.
2. Jeśli podpowiedź musi być wizualnie zwarta, można zamiast tego użyć `aria-label` lub `aria-labelledby`, ale zwykła treść tekstowa jest zazwyczaj lepsza.
3. Nie ustawiaj `aria-hidden="true"` na podpowiedzi ani na jej tekście.
4. Powiąż podpowiedź z opisywaną kontrolką za pomocą `aria-describedby` w tej kontrolce, wskazującego `id` podpowiedzi. W przeciwnym razie tekst ma nazwę, ale nigdy nie jest ogłaszany we właściwym momencie.
5. Jeśli skrypt wypełnia podpowiedź później, zadbaj, aby nigdy nie pozostawała pusta na stronie; usuń ją albo pozostaw w niej tekst.
6. Ograniczaj podpowiedzi do krótkich, nieistotnych wskazówek. Informacje potrzebne do wykonania zadania powinny znajdować się na samej stronie.

## Przykłady

```html incorrect
<button aria-describedby="tip-save">Zapisz</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Zapisz</button>
<div role="tooltip" id="tip-save">Zapisuje wersję roboczą. Naciśnij Ctrl+S, aby zapisać w dowolnej chwili.</div>
```
