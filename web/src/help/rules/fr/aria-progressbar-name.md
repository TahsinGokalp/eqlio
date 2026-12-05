---
title: Donner un nom à chaque barre de progression
criteria: 1.1.1
---

## Ce que cela signifie

Un élément avec `role="progressbar"` n'a pas de nom accessible. Une barre de progression indique l'avancement d'une tâche, comme un téléversement, une installation ou un formulaire en plusieurs étapes. Les utilisateurs voyants la comprennent grâce à sa position et au texte qui l'entoure. Les technologies d'assistance peuvent restituer la valeur, mais sans nom un lecteur d'écran dit seulement « barre de progression, 45 pour cent », et l'utilisateur ne sait pas à quelle tâche elle correspond.

C'est particulièrement important quand plusieurs choses se chargent en même temps, ou quand la barre de progression apparaît après une action et que l'utilisateur doit savoir qu'elle est liée à ce qu'il vient de faire.

La vérification trouve les barres de progression sans nom. Elle ne peut pas dire si le nom décrit clairement la tâche, ni si la valeur est mise à jour au fil de l'avancement.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent un pourcentage sans contexte.
- Les utilisateurs d'afficheur braille, qui voient la même valeur sans étiquette.
- Les personnes ayant un handicap cognitif qui ont besoin d'étiquettes claires pour comprendre ce qui se passe sur la page.

## Comment corriger

1. S'il existe un texte visible qui décrit la tâche, donnez-lui un `id` et faites-y référence avec `aria-labelledby` sur la barre de progression.
2. S'il n'y a pas de texte visible, ajoutez un `aria-label` comme « Téléversement de rapport.pdf ».
3. Envisagez l'élément natif `<progress>`, étiqueté par un `<label for>`.
4. Mettez à jour `aria-valuenow` au fil de l'avancement de la tâche. Si la progression ne peut pas être mesurée, omettez `aria-valuenow` pour que la barre soit restituée comme indéterminée.
5. Utilisez `aria-valuetext` lorsqu'un simple nombre n'est pas clair, par exemple « Étape 2 sur 4 ».
6. Quand la tâche se termine, informez l'utilisateur, par exemple avec un message d'état, plutôt que de laisser la barre disparaître en silence.

## Exemples

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="Téléversement de rapport.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
