---
title: Placer les éléments d'un composant dans le conteneur auquel ils appartiennent
criteria: 1.3.1
---

## Ce que cela signifie

Un élément a un `role` qui n'a de sens qu'à l'intérieur d'un type de conteneur particulier, mais il ne se trouve pas dans un tel conteneur. Par exemple, un `tab` doit être dans une `tablist`, une `option` dans une `listbox` ou dans un `group` à l'intérieur de celle-ci, un `listitem` dans une `list`, un `menuitem` dans un `menu` ou une `menubar`, un `treeitem` dans un `tree`, et une `row` dans une `table`, une `grid`, une `treegrid` ou un `rowgroup`.

L'élément et son conteneur forment un tout. Les technologies d'assistance utilisent le conteneur pour indiquer le nombre d'éléments, la position de l'élément courant dans l'ensemble et les touches qui permettent de passer de l'un à l'autre. Un élément orphelin peut être annoncé sans ce contexte, avec un mauvais rôle, ou pas du tout comme un élément interactif.

La vérification cherche le conteneur requis parmi les ancêtres de l'élément. Elle ne peut pas dire si le composant dans son ensemble se comporte comme ses rôles le promettent : des tests au clavier et avec un lecteur d'écran restent nécessaires.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui ne reçoivent pas les positions comme « onglet 2 sur 4 » et peuvent ne pas reconnaître les éléments comme faisant partie d'un même composant d'interface.
- Les utilisateurs d'afficheur braille, pour la même raison.
- Les utilisateurs du clavier, lorsque le comportement attendu des touches fléchées est lié au conteneur.

## Comment corriger

1. Entourez les éléments d'un élément ayant le rôle de conteneur requis, par exemple `role="tablist"` autour d'un ensemble d'onglets.
2. Repérez les éléments intermédiaires qui ajoutent leur propre rôle, comme un `<ul>` ou un `<li>`, et retirez ce rôle ou donnez-leur `role="none"` pour que la relation ne soit pas rompue.
3. Si les éléments sont rendus dans un composant distinct de leur conteneur, assurez-vous que le balisage final les imbrique toujours correctement.
4. Si l'élément ne fait pas vraiment partie d'un tel composant, retirez son rôle et utilisez plutôt du HTML simple.
5. Donnez un nom au conteneur, par exemple avec `aria-label`, lorsque la page contient plusieurs composants similaires.

## Exemples

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Aperçu</button>
  <button role="tab" aria-selected="false">Avis</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Détails du produit">
  <button role="tab" aria-selected="true">Aperçu</button>
  <button role="tab" aria-selected="false">Avis</button>
</div>
```
