---
title: Ne placer que des éléments de liste directement dans les listes
criteria: 1.3.1
---

## Ce que cela signifie

Un élément `<ul>` ou `<ol>` a un enfant direct qui n'est pas un `<li>`. Les listes ne peuvent contenir que des éléments `<li>`, ainsi que les éléments non affichés `<script>` et `<template>`. Tout le reste, comme un `<div>`, un `<p>`, du texte brut ou un `<li>` dont le rôle a été modifié avec ARIA, casse la structure.

Les lecteurs d'écran annoncent une liste avec son nombre d'éléments (« liste, 5 éléments ») et permettent de passer d'un élément à l'autre. Lorsque la structure est cassée, le nombre peut être faux, une partie du contenu peut être ignorée ou lue hors de la liste, et le passage d'un élément à l'autre ne fonctionne plus comme prévu.

La vérification n'examine que le balisage. Elle ne peut pas dire si le contenu doit vraiment être une liste ; une personne doit donc confirmer que la structure de liste correspond à ce qui est affiché.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui s'appuient sur l'annonce des listes et le nombre d'éléments pour comprendre des groupes de contenus liés.
- Les utilisateurs d'afficheurs braille, pour qui la structure de liste détermine la présentation du contenu.
- Les personnes qui utilisent des modes lecture ou des feuilles de style personnalisées, qui dépendent d'un balisage correct.

## Comment corriger

1. Assurez-vous que chaque enfant direct de `<ul>` et de `<ol>` est un `<li>`.
2. Placez les éléments englobants comme `<div>` à l'intérieur du `<li>` plutôt qu'autour.
3. Si un titre ou une note concerne la liste dans son ensemble, placez-le avant la liste, pas à l'intérieur.
4. Ne modifiez pas le rôle d'un `<li>` ou de la liste elle-même avec `role="presentation"` ou un autre rôle, sauf si vous supprimez volontairement la sémantique de liste.
5. Si un framework insère des éléments englobants autour de chaque élément, configurez-le pour qu'il affiche directement le `<li>` ou qu'il place l'élément englobant à l'intérieur.
6. Si le contenu n'est pas vraiment une liste, utilisez d'autres éléments plutôt que de le forcer dans une liste.

## Exemples

```html incorrect
<ul>
  <h3>Horaires d'ouverture</h3>
  <div><li>Du lundi au vendredi : de 9h00 à 18h00</li></div>
  <li>Samedi : de 10h00 à 14h00</li>
</ul>
```

```html correct
<h3>Horaires d'ouverture</h3>
<ul>
  <li>Du lundi au vendredi : de 9h00 à 18h00</li>
  <li>Samedi : de 10h00 à 14h00</li>
</ul>
```
