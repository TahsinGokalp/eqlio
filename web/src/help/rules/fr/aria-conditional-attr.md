---
title: N'utiliser les attributs ARIA que là où le rôle de l'élément les autorise
criteria: 4.1.2
---

## Ce que cela signifie

Certains attributs ARIA ne sont autorisés sur un élément que dans certaines conditions. Cette règle examine deux cas fréquents :

- Une case à cocher native, `<input type="checkbox">`, a une valeur `aria-checked` qui contredit son état coché réel. Le navigateur indique déjà si la case est cochée : `aria-checked` n'ajoute donc rien et, lorsqu'il n'est pas à jour, transmet des informations contradictoires aux technologies d'assistance.
- Une ligne de tableau (`<tr>`) utilise, dans un tableau ordinaire, des attributs réservés aux lignes d'une grille arborescente, comme `aria-expanded`, `aria-level`, `aria-posinset` ou `aria-setsize`. Les lignes d'un tableau simple ne peuvent être ni dépliées ni imbriquées : ces attributs n'y sont donc pas pris en charge.

Dans les deux cas, un lecteur d'écran peut annoncer un mauvais état, ou ignorer l'attribut, si bien que l'information que l'auteur voulait transmettre n'arrive jamais.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent entendre « non coché » pour une case cochée, ou ignorer qu'une ligne peut être dépliée.
- Les utilisateurs d'afficheur braille, qui reçoivent le même état erroné ou manquant.
- Les utilisateurs de commande vocale, dont les outils décrivent les composants d'interface à partir des mêmes informations.

## Comment corriger

1. Sur les cases à cocher natives, supprimez `aria-checked` et laissez l'attribut et la propriété `checked` porter l'état. Pour un état « partiellement coché », définissez plutôt la propriété `indeterminate` de l'élément par script.
2. Si vous devez conserver `aria-checked` pour une raison quelconque, assurez-vous que le script le met à jour à chaque changement de la case, pour que les deux ne se contredisent jamais. Le supprimer est plus simple et plus sûr.
3. Pour les lignes de tableau qui se déplient, se replient ou s'imbriquent, déterminez si le tableau est vraiment une grille arborescente. Si c'est le cas, placez `role="treegrid"` sur le `<table>` et fournissez le comportement au clavier qu'une grille arborescente exige.
4. S'il s'agit d'un simple tableau de données, retirez de ses lignes les attributs propres aux arborescences et proposez la commande d'affichage/masquage sous forme de bouton dans une cellule, avec `aria-expanded` sur ce bouton.
5. La vérification signale l'incohérence ; une personne doit encore confirmer que l'état restant correspond à ce qui est affiché à l'écran.

## Exemples

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">M'envoyer la lettre d'information</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">M'envoyer la lettre d'information</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Factures 2025</td><td>12 fichiers</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Factures 2025</button></td>
    <td>12 fichiers</td>
  </tr>
</table>
```
