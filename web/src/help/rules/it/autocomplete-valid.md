---
title: Usa valori autocomplete validi nei campi con dati personali
criteria: 1.3.5
---

## Cosa significa

Un campo del modulo ha un attributo `autocomplete` con un valore che il browser non riconosce, oppure il valore non è adatto al tipo di campo. HTML definisce un insieme fisso di token come `name`, `email`, `tel`, `street-address` e `postal-code`. Quando un campo ne usa uno correttamente, i browser possono compilarlo con i dati salvati e gli strumenti di assistenza possono aggiungervi icone o etichette familiari.

Un valore inventato (`autocomplete="mail"`), un errore di ortografia, token nell'ordine sbagliato o un token in contrasto con il tipo di input (come `autocomplete="email"` su una casella di controllo) fanno sì che nulla di tutto questo funzioni.

La verifica automatica può confermare che un valore è valido e adatto al tipo di campo. Non può dire se a un campo che raccoglie dati personali manca del tutto `autocomplete`, né se il token descrive ciò che il campo chiede davvero. Controlla entrambi gli aspetti manualmente.

## Chi ne risente

- Le persone con disabilità motorie, per le quali digitare è lento o faticoso e la compilazione automatica fa risparmiare molto sforzo.
- Le persone con disabilità cognitive o della memoria, che possono avere difficoltà a ricordare o a scrivere dati come un codice postale.
- Le persone che usano strumenti che aggiungono simboli o etichette semplificate ai tipi di campo noti.
- Gli utenti di dispositivi mobili, che traggono vantaggio dal dover premere meno tasti.

## Come correggere

1. Per ogni campo che chiede informazioni sull'utente, scegli il token che corrisponde al suo scopo: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` e così via.
2. Correggi ortografia e ordine. Le parti facoltative vengono prima: il nome di una sezione (`section-…`), poi `shipping` o `billing`, poi `home`, `work` o `mobile` per i campi di contatto, quindi il token del campo.
3. Assicurati che il token sia adatto al tipo di input; `tel` va su un campo di testo o telefonico, non su un campo numerico.
4. Usa `autocomplete="off"` solo quando c'è un motivo reale, come un codice monouso; è valido, ma elimina il vantaggio.
5. Non usare `autocomplete` per memorizzare etichette tue; usa invece un attributo `data-`.

## Esempi

```html incorrect
<label for="em">Email</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">CAP</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">Email</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">CAP</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
