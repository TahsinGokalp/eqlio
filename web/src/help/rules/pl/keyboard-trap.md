---
title: Pozwól fokusowi klawiatury opuścić każdą część strony
criteria: 2.1.2
---

## Co to oznacza

Użytkownicy klawiatury muszą móc przenieść fokus do części strony i z powrotem z niej wyjść, używając wyłącznie klawiatury. Pułapka na klawiaturę to miejsce, w którym fokus utyka: klawisz Tab ciągle wraca do tego samego elementu albo krąży w tej samej grupie elementów, a żaden klawisz go stamtąd nie wyprowadza. Częstymi przyczynami są osadzone odtwarzacze, edytory i źle zbudowane okna dialogowe.

Podczas skanowania prawdziwa przeglądarka przechodzi przez stronę klawiszem Tab, a gdy fokus przestaje się przesuwać dalej, próbuje klawisza Escape. Kontrola zgłasza błąd, gdy Tab utrzymuje fokus na jednym elemencie albo fokus krąży w części strony bez przycisku ani łącza, a Escape go nie uwalnia. Zgłasza tę część do sprawdzenia, gdy fokus krąży w części z przyciskami lub łączami, a Escape go nie uwalnia, ponieważ jeden z nich może ją zamykać, jak przycisk zamykający okno dialogowe.

Kontrola używa tylko klawiszy Tab i Escape. Widżet może dać się opuścić w inny, opisany sposób, a człowiek musi ocenić, czy ten sposób jest jasny dla użytkowników. Sprawdź zgłoszone części za pomocą klawiatury.

## Kogo to dotyczy

- Użytkowników klawiatury, którzy nie mogą dotrzeć do reszty strony i być może muszą ją przeładować lub zrezygnować.
- Użytkowników czytników ekranu, którzy poruszają się po stronie za pomocą klawiatury.
- Osoby korzystające z przełączników lub innych urządzeń wejściowych działających jak klawiatura.

## Jak to naprawić

1. Pozwól, aby Tab i Shift+Tab wyprowadzały fokus z każdego widżetu, także z osadzonych odtwarzaczy i edytorów tekstu.
2. Jeśli widżet potrzebuje klawisza Tab dla siebie, poinformuj użytkowników przed wejściem do niego, jak go opuścić, i zadbaj, aby ten sposób działał.
3. Okna dialogowe, które utrzymują fokus w środku, gdy są otwarte, muszą się zamykać klawiszem Escape i widocznym przyciskiem zamykania.
4. Gdy okno dialogowe się zamyka, przywróć fokus do elementu, który je otworzył.
5. Przejdź przez całą stronę klawiszami Tab i Shift+Tab i sprawdź, czy zawsze można przejść dalej.

## Przykłady

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Edytuj adres</h2>
  …
  <button type="button" onclick="closeDialog()">Zamknij</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
