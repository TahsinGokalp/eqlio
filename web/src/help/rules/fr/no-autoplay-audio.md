---
title: Ne pas lancer de son automatiquement sans moyen de l'arrêter
criteria: 1.4.2
---

## Ce que cela signifie

Un élément `<video>` ou `<audio>` porte l'attribut `autoplay` et joue du son pendant plus de trois secondes à l'ouverture de la page, sans composant d'interface sur l'élément pour le mettre en pause ou baisser le volume.

Un son qui démarre tout seul entre en concurrence avec tout ce que l'utilisateur écoute par ailleurs. Pour les utilisateurs de lecteurs d'écran, il peut couvrir la voix sur laquelle ils comptent pour trouver justement le composant qui l'arrêterait.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, dont la sortie vocale est masquée par le son de la page.
- Les personnes ayant des troubles de l'attention ou un handicap cognitif, facilement distraites par un son inattendu.
- Les personnes qui portent des aides auditives ou sont sensibles au bruit.
- Toute personne qui se trouve dans un endroit calme, au travail ou dans un lieu public.

## Comment corriger

1. Supprimez `autoplay` et laissez l'utilisateur lancer la lecture.
2. Si le média doit démarrer de lui-même, ajoutez l'attribut `muted` pour qu'il soit lu sans son jusqu'à ce que l'utilisateur l'active.
3. Ajoutez l'attribut `controls`, ou vos propres boutons de pause et de volume clairement étiquetés et placés avant le média, pour qu'ils soient faciles à trouver.
4. Si le son est court, gardez-le sous trois secondes et ne le répétez pas en boucle.
5. Assurez-vous que le composant n'arrête que le son de la page, pas le volume de tout l'appareil.

La vérification examine les attributs de l'élément et, lorsqu'elle le peut, la durée du média. Elle ne peut pas toujours connaître la durée à l'avance, ni savoir si un composant personnalisé ailleurs dans la page arrête le son ; elle peut donc vous demander de confirmer manuellement.

## Exemples

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
