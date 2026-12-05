---
title: Distinguer les liens dans le texte autrement que par la couleur
criteria: 1.4.1
---

## Ce que cela signifie

Un lien se trouve dans un paragraphe ou un autre bloc de texte, et seule sa couleur le distingue des mots qui l'entourent. Il n'a ni soulignement, ni graisse, ni bordure, ni autre repère visuel. Les personnes qui ne distinguent pas les deux couleurs voient une phrase ordinaire et n'ont aucun moyen de savoir qu'une partie est cliquable.

La couleur seule ne peut suffire que si le contraste entre la couleur du lien et celle du texte courant est d'au moins 3:1, et que le lien reçoit alors un repère autre que la couleur, comme un soulignement, au survol ou lorsqu'il a le focus. La plupart des couleurs de lien choisies pour rester discrètes n'atteignent pas ce contraste.

La vérification compare les couleurs et recherche les repères visuels courants. Elle ne voit pas toujours toutes les techniques de mise en forme, comme les images d'arrière-plan ou les pseudo-éléments ; une personne doit donc parfois confirmer qu'un lien signalé est vraiment difficile à repérer.

## Qui est concerné

- Les personnes ayant un trouble de la vision des couleurs, qui peuvent ne pas voir la différence de teinte.
- Les personnes malvoyantes, ou toute personne qui lit sur un écran sombre ou soumis à des reflets.
- Les personnes âgées, dont la perception du contraste est souvent réduite.
- Les personnes ayant un handicap cognitif, à qui des styles de lien clairs et familiers sont utiles.

## Comment corriger

1. Soulignez les liens qui apparaissent dans le texte courant. C'est le repère le plus simple et le plus largement compris.
2. Si la mise en page doit éviter les soulignements, utilisez une autre différence visible qui ne dépend pas de la couleur, comme une graisse plus forte associée à un contraste de 3:1 avec le texte courant, plus un soulignement ou un contour au survol et au focus.
3. Ne supprimez pas le soulignement avec `text-decoration: none` sans le remplacer par un autre repère.
4. Vérifiez aussi les couleurs des liens visités ; elles demandent le même traitement.
5. Les liens isolés, comme les menus de navigation ou les boutons, ne sont pas concernés par cette règle, car leur position montre déjà qu'ils sont interactifs.

## Exemples

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
