---
title: Placer les éléments de liste dans une liste
criteria: 1.3.1
---

## Ce que cela signifie

Un élément `<li>` ne se trouve pas dans un élément `<ul>`, `<ol>` ou `<menu>` (ni dans un élément avec `role="list"`). Un élément de liste n'a de sens qu'en tant que partie d'une liste. Isolé, il peut encore être affiché avec une puce par le navigateur, mais les technologies d'assistance ne savent pas à quelle liste il appartient, combien d'éléments elle compte, ni où elle commence et se termine.

Cela arrive souvent lorsque les éléments de liste sont répartis entre plusieurs composants, lorsqu'un `<div>` englobant remplace l'élément de liste, ou lorsque le rôle de la liste parente est modifié avec ARIA, par exemple `<ul role="navigation">`.

La vérification contrôle l'élément parent. Elle ne peut pas dire si un ensemble d'éléments est regroupé comme le suggère la présentation visuelle ; une personne doit donc regarder comment les éléments sont présentés.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui entendraient sinon « liste, 4 éléments » et pourraient passer d'un élément à l'autre.
- Les utilisateurs d'afficheurs braille, dont la sortie repose sur la structure de la liste.
- Les personnes qui utilisent des modes lecture ou leurs propres feuilles de style, qui reposent sur un balisage correct pour mettre en page le contenu.

## Comment corriger

1. Placez les éléments `<li>` dans un `<ul>` (pour des éléments non ordonnés) ou un `<ol>` (lorsque l'ordre compte).
2. Si un composant affiche des éléments `<li>` isolés, assurez-vous que le composant parent affiche l'élément de liste autour d'eux.
3. Ne remplacez pas le rôle de la liste parente. Si vous avez besoin d'une région (landmark) de navigation, placez la liste dans un élément `<nav>` plutôt que de donner `role="navigation"` à la liste.
4. Si l'élément ne fait pas du tout partie d'une liste, remplacez le `<li>` par un élément plus adapté, comme un `<p>` ou un `<div>`.
5. Si vous supprimez les puces avec CSS, gardez le balisage de liste ; certains navigateurs abandonnent la sémantique de liste lorsque `list-style: none` est défini, et ajouter `role="list"` au `<ul>` peut alors aider.

## Exemples

```html incorrect
<div class="menu">
  <li><a href="/">Accueil</a></li>
  <li><a href="/contact">Contact</a></li>
</div>
```

```html correct
<nav aria-label="Principale">
  <ul class="menu">
    <li><a href="/">Accueil</a></li>
    <li><a href="/contact">Contact</a></li>
  </ul>
</nav>
```
