---
title: Usa un codice di lingua valido sull'elemento html
criteria: 3.1.1
---

## Cosa significa

L'elemento `<html>` ha un attributo `lang`, ma il suo valore non è un tag di lingua riconoscibile. Le cause frequenti sono il nome completo di una lingua (`lang="english"`), un codice di paese usato come se fosse una lingua (`lang="uk"` per l'inglese, che in realtà indica l'ucraino), un trattino basso al posto del trattino (`lang="en_US"`) o un segnaposto rimasto da un modello.

I browser e gli screen reader leggono questo valore per scegliere una voce, le regole di pronuncia e i dizionari. Se non riescono a interpretarlo, lo ignorano e ricorrono a un valore predefinito, con lo stesso effetto di un attributo mancante. Un valore valido ma sbagliato, come `uk`, è peggio: il testo viene letto con le regole di un'altra lingua.

La verifica controlla che il sottotag della lingua principale sia un codice noto. Non può dire se quel codice corrisponde alla lingua del testo, quindi una persona deve comunque confermare che il contenuto e il valore coincidano.

## Chi ne risente

- Gli utenti di screen reader, che sentono la pagina con la voce o l'accento sbagliati.
- Le persone che usano strumenti di lettura ad alta voce come supporto alla lettura.
- Gli utenti braille, il cui output braille dipende dalle tabelle di lingua scelte.
- Le persone che usano la traduzione automatica, che può identificare male la lingua di partenza.

## Come correggere

1. Sostituisci il valore con un tag di lingua valido. La prima parte è un codice di lingua di due o tre lettere: `en`, `tr`, `de`, `fr`, `ja`.
2. Se aggiungi una regione, separala con un trattino, non con un trattino basso: `en-US`, `de-AT`, `pt-BR`.
3. Non usare codici di paese al posto dei codici di lingua. Per esempio, usa `sv` per lo svedese (non `se`), `da` per il danese (non `dk`) e `en` per l'inglese (non `uk` o `gb`).
4. Se il valore deriva da un'impostazione del server o del framework, correggilo alla fonte, così ogni pagina riceve il tag corretto.
5. Applica le stesse regole agli attributi `lang` di altri elementi all'interno della pagina.

## Esempi

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
