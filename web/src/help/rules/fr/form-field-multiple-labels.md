---
title: Utiliser un seul élément label par champ de formulaire
criteria: 3.3.2
---

## Ce que cela signifie

Un champ de formulaire est relié à plusieurs éléments `<label>`, soit par plusieurs `<label for>` ayant la même cible, soit par une combinaison d'un `<label>` englobant et d'un `<label for>`. Les navigateurs et les technologies d'assistance traitent ce cas de façon incohérente : certains lisent toutes les étiquettes, d'autres seulement la première, d'autres seulement la dernière. Les utilisateurs peuvent entendre un nom de champ incomplet ou déroutant.

Cela arrive souvent quand une indication ou un message d'erreur est balisé comme un second `<label>`, ou quand une maquette répète l'étiquette pour les petits écrans.

La vérification automatique compte les étiquettes qui pointent vers un champ. Elle ne peut pas dire laquelle porte le vrai nom, ni si le texte supplémentaire est une indication qui a sa place ailleurs ; décidez-en à partir du contenu.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent n'entendre qu'une partie de l'étiquette, ou entendre une indication là où ils attendent le nom du champ.
- Les utilisateurs de commande vocale, qui peuvent ne pas savoir quel texte d'étiquette prononcer pour atteindre le champ.
- Les personnes ayant un handicap cognitif, à qui une étiquette unique, claire et cohérente par champ profite.

## Comment corriger

1. Conservez un seul `<label>` par champ, contenant le nom du champ.
2. Transformez les textes d'aide, les exemples de format et les messages d'erreur en éléments ordinaires, comme un `<span>` ou un `<p>`, et reliez-les au champ avec `aria-describedby`.
3. Si une étiquette doit vraiment combiner plusieurs textes visibles, utilisez `aria-labelledby` avec une liste de valeurs `id` plutôt que des éléments `<label>` supplémentaires.
4. Ne combinez pas un `<label>` englobant avec un `<label for>` distinct pour le même champ.
5. Si une étiquette en double existe pour une autre taille d'écran, affichez ou masquez un seul élément avec CSS plutôt que d'en avoir deux.

## Exemples

```html incorrect
<label for="dob">Date de naissance</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Utilisez le format JJ/MM/AAAA</label>
```

```html correct
<label for="dob">Date de naissance</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Utilisez le format JJ/MM/AAAA</p>
```
