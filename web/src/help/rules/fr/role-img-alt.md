---
title: Nommer les éléments marqués comme images
criteria: 1.1.1
---

## Ce que cela signifie

Un élément a `role="img"` mais pas d'alternative textuelle : il n'a ni `aria-label`, ni `aria-labelledby`, ni `title`. Le rôle indique aux technologies d'assistance de traiter l'élément et tout son contenu comme une seule image ; le texte ou les éléments enfants qu'il contient sont donc masqués. Sans nom, un lecteur d'écran annonce « image » et rien de plus.

Cela arrive souvent avec des icônes dessinées en CSS, des images d'arrière-plan, des notes en étoiles, des emoji et des groupes de formes qui composent ensemble une seule image.

## Qui est concerné

- Les personnes aveugles et malvoyantes qui utilisent un lecteur d'écran ou un afficheur braille.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom pour désigner l'image.
- Les personnes qui utilisent des outils lisant le contenu de la page à voix haute.

## Comment corriger

1. Ajoutez un `aria-label` avec une courte description de ce que l'image apprend à l'utilisateur, comme « Note : 4 sur 5 ».
2. Si un texte visible de la page la décrit déjà, utilisez `aria-labelledby` avec l'`id` de ce texte.
3. Si l'élément est décoratif, retirez `role="img"` et masquez-le avec `aria-hidden="true"` plutôt que de lui donner un nom vide.
4. Si l'élément est une vraie image, envisagez d'utiliser un élément `<img>` avec `alt` plutôt qu'un rôle.
5. Ne comptez pas sur le seul `title` : il n'est pas affiché pour les utilisateurs du clavier ou d'écrans tactiles, et certains lecteurs d'écran l'ignorent.

La vérification peut dire si un nom existe. Elle ne peut pas dire si ce nom transmet ce qu'une personne voyante apprendrait de l'image ; une personne doit le vérifier.

## Exemples

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Note : 4 sur 5"></div>
<span role="img" aria-label="Fête">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
