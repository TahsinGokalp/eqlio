---
title: Donner à chaque cadre un titre qui le distingue des autres
criteria: 4.1.2
---

## Ce que cela signifie

Deux éléments `<iframe>` ou `<frame>` ou plus de la page partagent le même nom accessible, généralement le même attribut `title`. Les lecteurs d'écran peuvent lister tous les cadres d'une page et permettre d'accéder directement à l'un d'eux. Quand plusieurs entrées de cette liste sont identiques, par exemple trois fois « Contenu intégré », il faut entrer dans chacune pour découvrir ce qu'elle contient.

Le nom d'un cadre fonctionne comme une plaque sur une porte : il n'aide que si les plaques des différentes portes sont différentes. La vérification compare les noms et signale les doublons exacts. Elle ne peut pas dire si deux noms différents restent trop vagues pour être distingués, comme « Vidéo » et « Lecteur vidéo » ; cela demande le jugement d'une personne.

Si deux cadres chargent réellement le même contenu, leur donner le même nom peut être correct. Dans ce cas, demandez-vous si les deux cadres doivent vraiment figurer sur la page.

## Qui est concerné

- Les utilisateurs de lecteur d'écran qui parcourent une liste de cadres ou passent d'un cadre à l'autre.
- Les utilisateurs de commande vocale, qui peuvent prononcer le nom d'un cadre pour y déplacer le focus.
- Les personnes ayant un handicap cognitif, à qui des étiquettes claires et distinctes pour chaque zone de la page profitent.

## Comment corriger

1. Repérez les cadres qui partagent un nom et déterminez ce que chacun contient réellement.
2. Réécrivez chaque `title` pour qu'il décrive ce cadre précis : « Carte de notre bureau de Berlin » et « Carte de notre bureau de Munich » plutôt que deux fois « Carte ».
3. Gardez des titres courts et placez le mot distinctif le plus tôt possible, pour que la différence s'entende rapidement.
4. Si les cadres sont générés à partir d'un gabarit, transmettez au gabarit le sujet précis plutôt qu'un texte fixe.
5. Si un `aria-label` ou un `aria-labelledby` est aussi présent, n'oubliez pas qu'il remplace `title` ; rendez ce nom unique lui aussi.

## Exemples

```html incorrect
<iframe src="https://video.example/v/123" title="Vidéo"></iframe>
<iframe src="https://video.example/v/456" title="Vidéo"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Vidéo : configurer votre compte"></iframe>
<iframe src="https://video.example/v/456" title="Vidéo : inviter votre équipe"></iframe>
```
