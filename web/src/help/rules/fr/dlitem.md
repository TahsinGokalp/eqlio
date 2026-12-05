---
title: Placer les termes et les descriptions dans une liste de description
criteria: 1.3.1
---

## Ce que cela signifie

Un élément `<dt>` ou `<dd>` ne se trouve pas dans un `<dl>`. Ces éléments n'ont de sens que comme parties d'une liste de description : `<dt>` nomme un terme et `<dd>` en donne la description ou la valeur. Hors d'un `<dl>`, ils sont invalides et les navigateurs ne les exposent pas comme des éléments de liste : le lien entre chaque terme et sa description est perdu.

Un `<div>` qui entoure un terme et sa description est autorisé, mais seulement si ce `<div>` est lui-même un enfant direct d'un `<dl>`. Ce problème apparaît souvent quand un composant produit des paires `<dt>` et `<dd>` et que le `<dl>` qui les entoure manque ou est remplacé par un autre élément.

La vérification automatique trouve les éléments mal placés. Elle ne peut pas décider si vous vouliez une liste de description ou autre chose ; c'est une question d'appréciation du contenu.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui n'entendent plus que le contenu est une liste, combien d'éléments elle contient, ni quelle valeur va avec quel terme.
- Les utilisateurs d'afficheur braille, qui perdent la même structure.
- Les personnes qui utilisent des outils de remise en forme ou de simplification des pages, qui dépendent d'un balisage valide.

## Comment corriger

1. Entourez les éléments `<dt>` et `<dd>` d'un `<dl>`.
2. Si vous utilisez un `<div>` pour regrouper une paire à des fins de mise en forme, assurez-vous que ce `<div>` se trouve directement dans le `<dl>` et ne contient que des éléments `<dt>` et `<dd>`.
3. Vérifiez les gabarits et les composants qui produisent les paires séparément, et ajoutez le `<dl>` dans le parent qui les affiche.
4. Si le contenu n'est pas vraiment un ensemble de termes et de descriptions, remplacez `<dt>` et `<dd>` par des titres et des paragraphes, ou par une simple liste.

## Exemples

```html incorrect
<div class="specs">
  <dt>Poids</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Poids</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Couleur</dt><dd>Vert forêt</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Couleur</dt><dd>Vert forêt</dd></div>
</dl>
```
