---
title: Remplacer les rôles ARIA obsolètes par des rôles actuels
criteria: 4.1.2
---

## Ce que cela signifie

Un élément utilise une valeur `role` que les spécifications ARIA ont rendue obsolète. Les rôles obsolètes restent listés pour des raisons de rétrocompatibilité, mais il est demandé aux auteurs de ne pas les utiliser, et les navigateurs et les technologies d'assistance peuvent cesser de les prendre en charge, ou ne les avoir jamais bien pris en charge. Parmi les exemples figurent `directory` et les rôles de publication numérique `doc-biblioentry` et `doc-endnote`.

Un rôle obsolète peut être annoncé de façon vague, ou ignoré, si bien que l'élément est traité comme s'il n'avait pas de rôle. Dans les deux cas, la structure voulue par l'auteur, comme une liste d'entrées, n'est pas transmise de façon fiable.

La vérification reconnaît les rôles obsolètes dans les spécifications qu'elle connaît. Un rôle peut devenir obsolète dans une version ultérieure : il vaut donc la peine de consulter la spécification en vigueur lorsque vous créez de nouveaux composants.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent ne pas entendre qu'un ensemble d'éléments est une liste, ni combien d'éléments elle contient.
- Les utilisateurs d'afficheur braille, qui perdent les mêmes repères de structure.
- Les personnes qui naviguent par type d'élément, par exemple de liste en liste.

## Comment corriger

1. Pour `role="directory"`, utilisez plutôt une simple liste : un `<ul>` ou un `<ol>` avec des éléments `<li>`, ou `role="list"` et `role="listitem"` si vous ne pouvez pas utiliser d'éléments natifs.
2. Pour les éléments `doc-endnote`, retirez le rôle de chaque note et placez les notes comme éléments de liste dans une liste, à l'intérieur du conteneur marqué `role="doc-endnotes"`.
3. Pour les éléments `doc-biblioentry`, procédez de même dans un conteneur marqué `role="doc-bibliography"` : des éléments de liste dans une liste.
4. Si un rôle n'a été ajouté que comme point d'accroche pour les styles ou les scripts, utilisez plutôt une classe ou un attribut de données.
5. Vérifiez le résultat avec un lecteur d'écran pour confirmer que la liste et son nombre d'éléments sont annoncés.

## Exemples

```html incorrect
<ul role="directory">
  <li><a href="#intro">Introduction</a></li>
  <li><a href="#setup">Installation</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Introduction</a></li>
  <li><a href="#setup">Installation</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Données d'enquête de 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Données d'enquête de 2024.</li>
  </ol>
</section>
```
