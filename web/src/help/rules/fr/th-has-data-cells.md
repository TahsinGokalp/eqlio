---
title: S'assurer que chaque en-tête de tableau décrit des données
criteria: 1.3.1
---

## Ce que cela signifie

Un tableau de données a une cellule d'en-tête, marquée avec `<th>` ou un rôle d'en-tête, qui ne décrit aucune cellule de données. Souvent, un en-tête de colonne n'a aucune cellule en dessous, un en-tête de ligne n'a aucune cellule à côté, ou `<th>` a été utilisé seulement pour mettre du texte en gras.

Les lecteurs d'écran utilisent les cellules d'en-tête pour indiquer aux utilisateurs dans quelle ligne et quelle colonne ils se trouvent. Un en-tête qui ne décrit rien rend la structure du tableau confuse, et peut signifier que la relation réelle entre en-têtes et données n'est pas balisée correctement.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui parcourent les tableaux cellule par cellule et s'appuient sur les en-têtes.
- Les utilisateurs d'afficheurs braille, qui lisent une cellule à la fois.
- Les personnes qui utilisent des modes lecture ou des outils convertissant les tableaux dans d'autres formats.

## Comment corriger

1. Trouvez la cellule d'en-tête signalée et regardez la ligne et la colonne auxquelles elle appartient.
2. S'il manque des données, ajoutez les cellules qui vont sous l'en-tête ou à côté. Des cellules `<td>` vides conviennent là où il n'y a pas de valeur.
3. Si l'en-tête n'a pas sa place dans le tableau, supprimez-le.
4. Si la cellule n'est pas un en-tête mais seulement du texte mis en évidence, remplacez-la par `<td>` et mettez-la en forme avec CSS.
5. Si le tableau ne sert qu'à la mise en page, supprimez tous les éléments `<th>` et donnez-lui `role="presentation"`, ou mieux, utilisez CSS pour la mise en page.
6. Pour les en-têtes qui couvrent plusieurs colonnes ou lignes, définissez `colspan`, `rowspan` et `scope` pour que le navigateur puisse déterminer quelles cellules ils couvrent.

La vérification peut trouver les en-têtes sans cellules de données correspondantes. Une personne doit encore décider si la structure du tableau correspond au sens des données.

## Exemples

```html incorrect
<table>
  <tr><th>Nom</th><th>Fonction</th><th>Téléphone</th></tr>
  <tr><td>Ana Silva</td><td>Rédactrice</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Nom</th><th>Fonction</th></tr>
  <tr><td>Ana Silva</td><td>Rédactrice</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```
