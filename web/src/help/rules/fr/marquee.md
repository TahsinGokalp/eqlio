---
title: Remplacer le texte défilant marquee par un contenu statique
criteria: 2.2.2
---

## Ce que cela signifie

La page utilise un élément `<marquee>`. Il fait défiler du texte ou des images à l'écran de lui-même, et n'offre aucun moyen intégré de mettre en pause, d'arrêter ou de masquer le mouvement. L'élément est obsolète en HTML et les navigateurs le traitent de manière incohérente.

Un contenu en mouvement est difficile à lire et difficile à ignorer. Un texte qui défile sans cesse peut échapper entièrement aux lecteurs lents, et le mouvement détourne l'attention du reste de la page. Un contenu qui bouge pendant plus de cinq secondes à côté d'autres contenus doit pouvoir être mis en pause, arrêté ou masqué par l'utilisateur, et `<marquee>` ne le permet pas.

La vérification trouve l'élément lui-même. Elle ne détecte pas les autres types de contenu en mouvement, comme les animations CSS ou les bandeaux défilants créés par script, qui doivent être examinés par une personne au regard de la même exigence.

## Qui est concerné

- Les personnes ayant des troubles de l'attention ou un handicap cognitif, qui ont du mal à se concentrer sur le reste de la page tant que quelque chose bouge.
- Les personnes malvoyantes ou ayant des difficultés de lecture, dont la dyslexie, qui ne peuvent pas lire assez vite un texte en mouvement.
- Les utilisateurs de loupe d'écran, qui ne voient qu'une partie de l'écran et perdent le texte lorsqu'il sort de la vue.
- Les personnes ayant des troubles vestibulaires, pour qui le mouvement peut provoquer un malaise.

## Comment corriger

1. Supprimez l'élément `<marquee>` et affichez son contenu sous forme de texte statique ordinaire.
2. Si le contenu est une liste d'actualités ou d'annonces, affichez-la sous forme de liste courte, ou affichez un élément à la fois et permettez de passer de l'un à l'autre avec des boutons.
3. Si vous devez garder le mouvement, créez-le avec CSS ou un script et fournissez un composant visible de pause ou d'arrêt qui fonctionne au clavier.
4. Respectez la requête média `prefers-reduced-motion` en désactivant l'animation pour les personnes qui demandent moins de mouvement.
5. Assurez-vous que le message complet est disponible sans attendre qu'il ait fini de défiler.

## Exemples

```html incorrect
<marquee>Nos bureaux sont fermés lundi pour maintenance.</marquee>
```

```html correct
<p class="notice">Nos bureaux sont fermés lundi pour maintenance.</p>
```
