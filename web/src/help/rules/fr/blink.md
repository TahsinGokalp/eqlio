---
title: Supprimer le texte clignotant créé avec l'élément blink
criteria: 2.2.2
---

## Ce que cela signifie

La page utilise un élément `<blink>`. C'était une façon non standard de faire clignoter du texte, et il ne fait pas partie du HTML. Les navigateurs modernes ne l'animent plus, mais tout navigateur ou outil qui le fait encore ne donne aux utilisateurs aucun moyen d'arrêter le clignotement.

Les WCAG demandent que tout ce qui clignote, défile ou bouge automatiquement pendant plus de cinq secondes, à côté d'autres contenus, puisse être mis en pause, arrêté ou masqué. `<blink>` n'offre aucune commande de ce type. Même quand il ne clignote pas, c'est un balisage invalide qui n'ajoute aucun sens et peut perturber les outils qui traitent la page.

La vérification automatique se contente de trouver l'élément. Elle ne peut pas dire si une animation CSS ou un script ailleurs fait clignoter du texte de la même façon ; recherchez-les manuellement.

## Qui est concerné

- Les personnes ayant des troubles de l'attention ou un handicap cognitif, que le contenu en mouvement distrait et qui peuvent ne plus réussir à se concentrer sur le reste de la page.
- Les personnes malvoyantes ou ayant des difficultés de lecture, qui ne peuvent pas lire un texte qui disparaît sans cesse.
- Les utilisateurs de loupe d'écran, qui peuvent perdre leur position quand le contenu change.
- Les personnes photosensibles, pour qui un contenu clignotant peut être pénible.

## Comment corriger

1. Supprimez l'élément `<blink>` et conservez son texte dans un élément adapté, comme `<strong>` ou `<span>`.
2. Si vous devez attirer l'attention sur quelque chose, utilisez une mise en valeur statique : graisse, couleur suffisamment contrastée, icône ou titre.
3. Ne recréez pas l'effet avec une animation CSS ou un script. Si un mouvement est vraiment nécessaire, arrêtez-le en moins de cinq secondes ou fournissez un bouton de pause visible.
4. Respectez le réglage `prefers-reduced-motion` pour toute animation que vous conservez.
5. Assurez-vous que le sens ne repose pas uniquement sur la mise en valeur visuelle ; des mots comme « Important : » aident tout le monde.

## Exemples

```html incorrect
<p><blink>Les soldes se terminent ce soir !</blink></p>
```

```html correct
<p><strong>Les soldes se terminent ce soir !</strong></p>
```
