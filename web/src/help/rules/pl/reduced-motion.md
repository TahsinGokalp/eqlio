---
title: Zatrzymuj animacje, gdy użytkownik prosi o ograniczenie ruchu
criteria: 2.2.2, 2.3.3
---

## Co to oznacza

Wiele osób włącza w systemie operacyjnym lub przeglądarce ustawienie ograniczenia ruchu, ponieważ poruszająca się treść je rozprasza lub źle się po niej czują. Strony mogą odczytać to ustawienie za pomocą funkcji mediów `prefers-reduced-motion`. Treść, która porusza się sama dłużej niż pięć sekund, musi dać się wstrzymać, zatrzymać lub ukryć, a ruch wywołany interakcją powinno dać się wyłączyć.

Ta kontrola jest uruchamiana tylko wtedy, gdy projekt włącza tryb ograniczonego ruchu. Podczas skanowania prawdziwa przeglądarka wczytuje stronę, a następnie włącza `prefers-reduced-motion: reduce` bez jej przeładowania. Kontrola zgłasza animacje CSS i Web Animations, które nadal trwają bez końca lub jeszcze ponad pięć sekund. Obserwuje też stronę przez około 1,5 sekundy i zgłasza elementy, które nadal poruszają się wewnątrz nieruchomego elementu nadrzędnego albo pojawiają się i znikają, na przykład pasek informacyjny lub karuzelę przesuwaną skryptem.

Każdy wynik pozostaje do sprawdzenia i nigdy nie jest zgłaszany jako błąd. Przycisk pauzy lub zatrzymania również spełnia kryterium sukcesu 2.2.2, gdy strona ignoruje ustawienie, a 2.3.3 jest kryterium sukcesu poziomu AAA. Ponieważ ustawienie jest włączane po wczytaniu strony, skrypt, który odczytuje je tylko podczas wczytywania, jest traktowany jako ignorujący je. Wideo sprawdzają kontrole multimediów, a nie ta reguła.

## Kogo to dotyczy

- Osoby z zaburzeniami błędnika, u których ruch, przybliżanie lub przesuwanie treści może wywołać zawroty głowy lub mdłości.
- Osoby z trudnościami z uwagą lub w czytaniu, które nie mogą skupić się na tekście, gdy obok coś się porusza.
- Osoby z migreną, u których ruch może wywołać atak.

## Jak to naprawić

1. Umieść animacje, które nie są niezbędne, wewnątrz `@media (prefers-reduced-motion: no-preference)` albo wyłącz je wewnątrz `@media (prefers-reduced-motion: reduce)`.
2. W skryptach sprawdzaj `matchMedia('(prefers-reduced-motion: reduce)')` przed uruchomieniem ruchu i nasłuchuj jego zdarzenia `change`, aby ruch zatrzymywał się także wtedy, gdy ustawienie zmieni się później.
3. Daj karuzelom, paskom informacyjnym i innej treści poruszającej się dłużej niż pięć sekund widoczny przycisk wstrzymania lub zatrzymania.
4. Włącz samodzielnie ustawienie ograniczenia ruchu i sprawdź, czy nic na stronie nie porusza się dalej.

## Przykłady

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
