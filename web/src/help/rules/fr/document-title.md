---
title: Donner un titre à chaque page
criteria: 2.4.2
---

## Ce que cela signifie

La page n'a pas d'élément `<title>` dans son `<head>`, ou le titre est vide. Le titre de page est la première chose qu'un lecteur d'écran annonce au chargement d'une page, et c'est le texte affiché dans les onglets du navigateur, l'historique, les favoris et les résultats de recherche.

Sans lui, les utilisateurs ne peuvent pas savoir sur quelle page ils sont arrivés ni distinguer les onglets ouverts. Les navigateurs affichent alors l'adresse à la place, ce qui aide rarement.

La vérification automatique confirme qu'un titre non vide existe. Elle ne peut pas dire si le titre décrit la page. Un titre comme « Sans titre », « Accueil » sur toutes les pages, ou le même nom de site partout passe la vérification mais laisse les utilisateurs dans le doute. Dans les applications monopages, vérifiez aussi que le titre change quand la vue change.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent le titre en premier et s'en servent pour confirmer où ils se trouvent.
- Les personnes ayant un handicap cognitif ou des troubles de la mémoire, qui ont besoin de titres clairs pour se repérer parmi les onglets et les pages.
- Les personnes qui ont de nombreux onglets ouverts, dont les utilisateurs du clavier et de loupe d'écran, qui passent de l'un à l'autre grâce au titre.

## Comment corriger

1. Ajoutez un élément `<title>` dans le `<head>` de chaque page.
2. Décrivez d'abord le contenu propre de la page, puis le nom du site : « Historique des commandes – Boulangerie Northwind ».
3. Rendez chaque titre unique sur le site, pour que les pages se distinguent dans l'historique et les favoris.
4. Indiquez un état important lorsque c'est utile, comme « Erreur : Paiement » après un envoi qui a échoué, ou le numéro de l'étape dans un formulaire en plusieurs étapes.
5. Dans une application monopage, mettez à jour `document.title` à chaque changement de vue.
6. Gardez des titres concis ; les onglets et les résultats de recherche tronquent les titres longs.

## Exemples

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Historique des commandes – Boulangerie Northwind</title>
</head>
```
