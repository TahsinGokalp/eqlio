---
title: Faire pointer l'attribut headers vers des cellules d'en-tête du même tableau
criteria: 1.3.1
---

## Ce que cela signifie

Une cellule de tableau a un attribut `headers`, mais une ou plusieurs des valeurs `id` qu'il contient ne correspondent à aucune cellule du même tableau. L'`id` est peut-être mal orthographié, appartient à une cellule d'un autre tableau, manque complètement ou renvoie à la cellule elle-même.

L'attribut `headers` liste les cellules d'en-tête qui décrivent une cellule de données, pour qu'un lecteur d'écran puisse les annoncer pendant que l'utilisateur parcourt le tableau. Lorsque le lien est rompu, l'utilisateur entend les mauvais en-têtes ou aucun, et ne sait plus ce que signifie une valeur.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui s'appuient sur les en-têtes annoncés pour comprendre chaque valeur.
- Les utilisateurs d'afficheurs braille, qui lisent une cellule à la fois.
- Les personnes qui utilisent des outils convertissant les tableaux dans d'autres formats, comme les modes lecture.

## Comment corriger

1. Pour chaque `id` de l'attribut `headers`, vérifiez qu'une cellule d'en-tête portant exactement cet `id` existe dans le même tableau. Les valeurs sont sensibles à la casse et séparées par des espaces.
2. Corrigez les valeurs mal orthographiées et supprimez celles qui n'existent plus.
3. Assurez-vous qu'une cellule ne liste pas son propre `id`.
4. Donnez à chaque cellule d'en-tête un `id` unique, et utilisez `<th>` pour ces cellules.
5. Pour un tableau simple avec une ligne d'en-têtes de colonnes et éventuellement une colonne d'en-têtes de lignes, vous pouvez généralement supprimer `headers` et utiliser plutôt `<th>` avec `scope`.

La vérification confirme que les références aboutissent. Elle ne peut pas dire si les en-têtes choisis sont les bons pour chaque cellule ; lisez donc le tableau avec un lecteur d'écran ou vérifiez l'association manuellement.

## Exemples

```html incorrect
<table>
  <tr><th id="item">Article</th><th id="price">Prix</th></tr>
  <tr><td headers="itme">Thé</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Article</th><th id="price">Prix</th></tr>
  <tr><td headers="item">Thé</td><td headers="price">3,50</td></tr>
</table>
```
