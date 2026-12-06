---
title: Donner une étiquette à chaque liste déroulante
criteria: 4.1.2
---

## Ce que cela signifie

Un élément `<select>` n'a pas de nom accessible. Aucun `<label>` ne lui est associé, et il n'a ni `aria-label` ni `aria-labelledby`. Un lecteur d'écran annonce une zone de liste et l'option sélectionnée, mais pas à quoi sert ce choix.

Une personne voyante peut deviner la fonction grâce au texte voisin ou à la première option, comme « Choisir… ». Les technologies d'assistance ne font pas ce lien, et la première option disparaît de la vue dès qu'une autre est sélectionnée.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui entendent une liste sans explication de son usage.
- Les utilisateurs de la commande vocale, qui ont besoin d'une étiquette visible à prononcer pour sélectionner le champ.
- Les personnes ayant un handicap cognitif, à qui une étiquette claire et toujours présente est utile.
- Les utilisateurs de la souris et des écrans tactiles, qui peuvent cliquer sur un vrai `<label>` pour donner le focus au champ.

## Comment corriger

1. Ajoutez un `<label>` visible avec un attribut `for` qui correspond à l'`id` du `<select>`, ou placez le `<select>` à l'intérieur du `<label>`.
2. Si la mise en page comporte un texte visible qui sert d'étiquette, comme un en-tête de colonne de tableau, faites pointer `aria-labelledby` vers lui.
3. N'utilisez `aria-label` que lorsqu'il n'y a vraiment pas de place pour un texte visible, et rendez la fonction claire par le contexte.
4. Ne comptez pas sur une option d'invite comme « Sélectionner… » ni sur `title` comme seule étiquette.
5. Gardez un texte d'étiquette court et identique à ce que les personnes voient, pour que les utilisateurs de la commande vocale puissent le prononcer.

La vérification peut dire si un nom existe. Elle ne peut pas dire si ce nom est clair ; une personne doit en juger.

## Exemples

```html incorrect
<p>Pays</p>
<select id="country">
  <option value="">Choisir…</option>
  <option value="de">Allemagne</option>
</select>
```

```html correct
<label for="country">Pays</label>
<select id="country">
  <option value="">Choisir…</option>
  <option value="de">Allemagne</option>
</select>
```
