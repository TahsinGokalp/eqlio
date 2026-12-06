---
title: Nie używaj atrybutów ARIA zabronionych dla danego elementu
criteria: 4.1.2
---

## Co to oznacza

Element używa atrybutu ARIA, który jest wyraźnie zabroniony dla jego roli. Najczęściej chodzi o nazwę, `aria-label` lub `aria-labelledby`, w elemencie, który nie może jej mieć. Dotyczy to zwykłych elementów `<div>` i `<span>` bez roli (ich rolą jest `generic`), elementów z `role="presentation"` lub `role="none"` oraz ról na poziomie tekstu, takich jak `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` i `caption`.

Przeglądarki i czytniki ekranu obsługują te atrybuty niespójnie. Niektóre ignorują etykietę, więc tekst nigdy nie dociera do użytkownika; inne odczytują ją zamiast treści, więc ginie widoczny tekst. Tak czy inaczej, autor nie może polegać na tym, co usłyszy użytkownik.

Kontrola wykrywa zabroniony atrybut. Nie wie, co autor chciał nim przekazać, dlatego trzeba samodzielnie zdecydować, jak poprawnie wyrazić tę informację.

## Kogo to dotyczy

- Użytkowników czytników ekranu, którzy w zależności od oprogramowania mogą nie usłyszeć etykiety albo treści, którą zastąpiła.
- Użytkowników monitorów brajlowskich, którzy napotykają tę samą niespójność.
- Użytkowników sterowania głosem, którzy nie mogą polegać na etykiecie, aby wskazać element.

## Jak to naprawić

1. Ustal, czemu miała służyć etykieta. Jeśli dodaje informację, którą osoby widzące otrzymują z ikony lub symbolu, umieść tę informację jako widoczny tekst albo tekst ukryty wizualnie wewnątrz elementu.
2. Jeśli element jest w rzeczywistości obrazem złożonym z tekstu lub symboli, na przykład oceną w gwiazdkach, nadaj mu `role="img"` i zachowaj `aria-label`.
3. Jeśli element jest w rzeczywistości interaktywny, użyj właściwej kontrolki, takiej jak `<button>`, która może mieć nazwę.
4. Jeśli etykieta powtarza widoczny tekst, po prostu ją usuń.
5. W przypadku `role="none"` lub `role="presentation"` usuń rolę lub atrybut; element nie może być jednocześnie wyłączony z semantyki i mieć nazwy.

## Przykłady

```html incorrect
<span aria-label="Ocena: 4 na 5">★★★★☆</span>
<p aria-label="Ważne">Płatność należy uiścić do pierwszego dnia miesiąca.</p>
```

```html correct
<span role="img" aria-label="Ocena: 4 na 5">★★★★☆</span>
<p><strong>Ważne:</strong> Płatność należy uiścić do pierwszego dnia miesiąca.</p>
```
