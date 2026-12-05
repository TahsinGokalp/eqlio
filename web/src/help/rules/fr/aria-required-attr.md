---
title: Ajouter les états et propriétés dont un rôle a besoin
criteria: 4.1.2
---

## Ce que cela signifie

Un élément a un `role` qui a besoin de certains états ou propriétés ARIA pour fonctionner, et au moins l'un d'eux manque. Par exemple, `role="checkbox"` et `role="switch"` ont besoin de `aria-checked`, `role="slider"` a besoin de `aria-valuenow`, et `role="combobox"` a besoin de `aria-expanded`. Les éléments natifs comme `<input type="checkbox">` fournissent ces informations d'eux-mêmes ; les composants personnalisés construits à partir de `<div>` ou de `<span>` doivent les fournir dans le code.

Sans l'attribut requis, les technologies d'assistance ne peuvent pas restituer l'état actuel du composant. Un lecteur d'écran peut dire « case à cocher » sans préciser si elle est cochée, ou « curseur » sans valeur : l'utilisateur ne peut pas savoir dans quel état se trouve le composant d'interface ni si son action a changé quelque chose.

La vérification trouve les attributs manquants. Elle ne peut pas dire si les valeurs que vous définissez restent à jour au fil des interactions de l'utilisateur : cela doit encore être testé.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui n'entendent pas si un composant d'interface est activé ou désactivé, ouvert ou fermé, ni quelle valeur il contient.
- Les utilisateurs d'afficheur braille, qui perdent les mêmes informations d'état.
- Les utilisateurs de commande vocale et de contacteur, dont les outils peuvent décrire le composant d'interface de façon incorrecte.

## Comment corriger

1. Si possible, utilisez plutôt l'élément natif : `<input type="checkbox">`, `<input type="range">` ou `<select>`. Le navigateur gère alors l'état pour vous.
2. Si vous conservez le composant personnalisé, ajoutez chaque attribut requis avec une valeur initiale valide, comme `aria-checked="false"`.
3. Mettez à jour l'attribut par script à chaque changement d'état, que ce soit à la souris, au clavier ou au toucher.
4. Vérifiez que le `role` est bien celui que vous vouliez. Si un attribut requis n'a pas de sens pour votre composant, celui-ci a peut-être besoin d'un autre rôle.
5. Testez le composant avec un lecteur d'écran pour confirmer que l'état est annoncé et qu'il change lorsque vous l'utilisez.

## Exemples

```html incorrect
<div role="checkbox" tabindex="0">M'avertir par e-mail des nouvelles versions</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Choisir une ville</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">M'avertir par e-mail des nouvelles versions</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Choisir une ville</div>
```
