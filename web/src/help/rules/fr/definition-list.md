---
title: Limiter les listes de description aux termes et aux descriptions
criteria: 1.3.1
---

## Ce que cela signifie

Un élément `<dl>` contient autre chose que ce qu'une liste de description peut contenir. Un `<dl>` est une liste de groupes nom-valeur : chaque groupe comporte un ou plusieurs termes `<dt>` suivis d'une ou plusieurs descriptions `<dd>`. Directement dans un `<dl>`, seuls sont admis les éléments `<dt>` et `<dd>`, des éléments `<div>` qui entourent chacun un groupe complet, ainsi que `<script>` ou `<template>`.

Quand un `<p>`, un `<span>`, un titre ou du texte isolé se trouve directement dans la liste, ou qu'un `<dd>` précède tout `<dt>`, la structure est rompue. Les technologies d'assistance peuvent alors indiquer un mauvais nombre d'éléments, sauter du contenu ou ne pas associer les termes à leurs descriptions.

La vérification automatique examine la structure du balisage. Elle ne peut pas dire si une liste de description est le bon choix au départ ; une personne doit décider si le contenu est vraiment un ensemble de termes et de valeurs.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui s'appuient sur la structure de la liste pour savoir combien d'éléments elle contient et quelle description correspond à quel terme.
- Les utilisateurs d'afficheur braille, qui reçoivent la même structure sous une autre forme.
- Les personnes qui utilisent des outils de lecture ou de remise en forme qui dépendent d'un balisage correct.

## Comment corriger

1. Assurez-vous que chaque enfant du `<dl>` est un `<dt>`, un `<dd>`, un `<div>`, un `<script>` ou un `<template>`.
2. Placez chaque groupe dans l'ordre : d'abord le ou les termes `<dt>`, puis la ou les descriptions `<dd>`.
3. Déplacez les titres, les paragraphes et tout autre contenu hors du `<dl>`, ou dans un `<dd>`.
4. Si vous avez besoin d'un conteneur pour la mise en forme, utilisez un `<div>` autour d'un seul groupe exactement, et n'y placez que des éléments `<dt>` et `<dd>`.
5. Si le contenu n'est pas un ensemble de termes et de valeurs, utilisez plutôt une simple liste ou des paragraphes.

## Exemples

```html incorrect
<dl>
  <h3>Livraison</h3>
  <dd>2 à 4 jours ouvrés</dd>
  <dt>Délai de livraison</dt>
  <span>Retours : 30 jours</span>
</dl>
```

```html correct
<h3>Livraison</h3>
<dl>
  <dt>Délai de livraison</dt>
  <dd>2 à 4 jours ouvrés</dd>
  <div><dt>Retours</dt><dd>30 jours</dd></div>
</dl>
```
