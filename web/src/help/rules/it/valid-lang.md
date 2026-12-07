---
title: Usa codici di lingua validi per le parti della pagina
criteria: 3.1.2
---

## Che cosa significa

Un elemento all'interno della pagina ha un attributo `lang` il cui valore non è un codice di lingua riconosciuto, come `lang="english"`, `lang="fr_FR"` o un codice inventato. L'attributo `lang` dice al software in quale lingua è scritto un passaggio.

Gli screen reader lo usano per passare alla voce e alla pronuncia giuste. Con un codice non valido continuano a leggere nella lingua principale della pagina, quindi una citazione francese letta con le regole dell'italiano può essere difficile o impossibile da capire. I browser usano la lingua anche per la sillabazione, il controllo ortografico e la traduzione.

## Chi ne è colpito

- Chi usa uno screen reader, che sente pronunciare male i passaggi in lingua straniera.
- Chi usa il braille, il cui display può applicare le regole di contrazione sbagliate.
- Chi usa strumenti di traduzione o funzioni di sintesi vocale.
- Chi ha bisogno di una sillabazione e di una scelta dei caratteri corrette per leggere bene.

## Come correggere

1. Sostituisci il valore con un tag di lingua valido: un codice di lingua di due o tre lettere come `fr`, `de` o `tr`.
2. Se ti serve una regione, aggiungila dopo un trattino, come `en-GB` o `pt-BR`. Usa un trattino, non un trattino basso.
3. Rimuovi gli attributi `lang` vuoti o privi di significato invece di tirare a indovinare.
4. Marca solo i passaggi che sono davvero in un'altra lingua. I nomi e le parole entrati nella lingua principale di solito non hanno bisogno di un proprio `lang`.
5. Assicurati che anche l'elemento `<html>` abbia un `lang` valido; questo è verificato da una regola a parte.

La verifica conferma che il codice è valido. Non può dire se corrisponda alla lingua effettiva del testo, quindi deve verificarlo una persona.

## Esempi

```html incorrect
<p>Come si dice a Parigi, <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Come si dice a Parigi, <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
