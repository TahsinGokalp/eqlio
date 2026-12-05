---
title: Placer le bon type d'éléments dans les composants composites et les listes
criteria: 1.3.1
---

## Ce que cela signifie

Un élément a un `role` qui attend des rôles enfants particuliers, mais son contenu ne correspond pas. Certains rôles n'ont de sens que comme conteneurs d'éléments précis : une `list` contient des éléments `listitem`, une `listbox` contient des éléments `option`, une `tablist` contient des éléments `tab`, un `menu` contient des éléments de menu, un `tree` contient des éléments `treeitem`, et une `table` ou une `grid` contient des lignes. Ici, le conteneur ne contient aucun des éléments attendus, ou contient directement des éléments ayant d'autres rôles.

Les technologies d'assistance s'appuient sur cette structure pour indiquer le nombre d'éléments, celui qui est sélectionné et la façon de passer de l'un à l'autre. Quand elle est rompue, un lecteur d'écran peut annoncer « liste, 0 élément » ou ne pas trouver les options du tout, et le comportement au clavier attendu par les utilisateurs peut ne pas fonctionner.

La vérification examine les rôles présents dans le balisage. Elle ne peut pas dire si des éléments ajoutés plus tard par script rempliront correctement le conteneur : testez donc le composant dans chacun de ses états.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui perdent le nombre d'éléments, leur position et l'information de sélection.
- Les utilisateurs d'afficheur braille, pour la même raison.
- Les utilisateurs du clavier dont la technologie d'assistance s'appuie sur la structure pour passer d'un élément à l'autre.

## Comment corriger

1. Vérifiez quels rôles enfants le rôle du conteneur exige, et donnez ce rôle à chaque élément, par exemple `role="option"` dans une `listbox`.
2. Retirez tout élément situé entre le conteneur et ses éléments qui ajoute son propre rôle. Un cas fréquent est un `<li>` dans `role="tablist"` : le `<li>` garde son rôle d'élément de liste, marquez-le donc `role="none"` ou restructurez le balisage.
3. Déplacez hors du conteneur les titres, les boutons et tout autre contenu sans rapport.
4. Si le conteneur est volontairement vide pendant le chargement du contenu, envisagez d'ajouter `aria-busy="true"` et de le remplir avant de l'afficher.
5. Si l'élément ne se comporte pas vraiment comme ce composant, retirez le rôle et utilisez plutôt du HTML simple.

## Exemples

```html incorrect
<div role="listbox" tabindex="0" aria-label="Taille">
  <div>Petite</div>
  <div>Moyenne</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Taille">
  <div role="option" aria-selected="true">Petite</div>
  <div role="option" aria-selected="false">Moyenne</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Aperçu</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Aperçu</button></li>
</ul>
```
