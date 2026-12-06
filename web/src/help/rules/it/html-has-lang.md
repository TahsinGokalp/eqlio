---
title: Indica la lingua della pagina sull'elemento html
criteria: 3.1.1
---

## Cosa significa

L'elemento `<html>` non ha l'attributo `lang`, oppure è vuoto. Senza di esso, i browser e la tecnologia assistiva devono indovinare in quale lingua è scritta la pagina. Gli screen reader di solito ricorrono alla voce predefinita dell'utente, quindi una pagina in tedesco può essere letta ad alta voce con le regole di pronuncia inglesi e diventare difficile o impossibile da capire.

L'impostazione della lingua influisce anche su altri aspetti: quali dizionari di sillabazione e di controllo ortografico si applicano, come gli strumenti di traduzione trattano la pagina e quali glifi vengono scelti per alcuni sistemi di scrittura.

La verifica conferma solo che è presente un valore `lang`. Non può dire se il valore corrisponde alla lingua in cui il testo è davvero scritto; deve confermarlo una persona che conosce il contenuto.

## Chi ne risente

- Gli utenti di screen reader, che hanno bisogno della voce e delle regole di pronuncia giuste per capire il testo.
- Le persone che usano la sintesi vocale o strumenti di lettura ad alta voce come supporto alla lettura, tra cui molte persone con dislessia.
- Le persone che si affidano alla traduzione automatica, che funziona meglio quando la lingua di partenza è nota.
- Gli utenti di display braille, perché le tabelle di conversione braille dipendono dalla lingua.

## Come correggere

1. Aggiungi all'elemento `<html>` un attributo `lang` con la lingua principale della pagina, come `lang="en"`, `lang="tr"` o `lang="de"`.
2. Usa un tag di lingua valido. Un sottotag di regione è facoltativo (`en-GB`, `pt-BR`); aggiungilo solo quando la variante regionale è importante.
3. In un sito che offre più lingue, imposta il valore per ogni pagina dalla stessa fonte che sceglie la lingua del contenuto, così non va mai fuori sincronia.
4. Per i passaggi in un'altra lingua all'interno della pagina, aggiungi `lang` all'elemento che li racchiude, per esempio `<blockquote lang="fr">`.
5. Assicurati che le applicazioni a pagina singola aggiornino l'attributo quando l'utente cambia lingua senza ricaricare la pagina.

## Esempi

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Orari di apertura</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="it">
  <head><title>Orari di apertura</title></head>
  <body>...</body>
</html>
```
