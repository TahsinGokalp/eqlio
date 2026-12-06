---
title: Faire nettement ressortir le texte sur son arrière-plan
criteria: 1.4.3
---

## Ce que cela signifie

La couleur de ce texte et celle de son arrière-plan sont trop proches. Les WCAG mesurent cette différence par un rapport de contraste, de 1:1 (aucune différence) à 21:1 (noir sur blanc). Le texte normal doit atteindre au moins 4,5:1. Le texte de grande taille doit atteindre au moins 3:1 ; est considéré comme grand un texte de 24 pixels CSS ou plus, ou d'environ 18,7 pixels ou plus en gras.

Un texte en dessous de ces rapports est difficile, voire impossible à lire pour beaucoup de personnes, surtout sur un téléphone en plein soleil ou sur un écran de mauvaise qualité.

La vérification automatique calcule le rapport à partir des couleurs calculées. Elle ne peut pas toujours déterminer l'arrière-plan : un texte sur une image, un dégradé, un calque semi-transparent ou un pseudo-élément peut être signalé comme à examiner plutôt que comme clairement conforme ou non conforme. Vérifiez-les à l'œil avec une pipette de couleur. Les composants d'interface désactivés, les logos et le texte purement décoratif ne sont pas concernés.

## Qui est concerné

- Les personnes malvoyantes, qui ont besoin d'un contraste élevé pour distinguer les lettres.
- Les personnes ayant un trouble de la vision des couleurs, pour qui certaines paires de couleurs paraissent bien plus proches que pour d'autres.
- Les personnes âgées, dont la sensibilité au contraste diminue souvent avec l'âge.
- Toute personne qui lit en pleine lumière ou sur un écran sombre ou de faible qualité.

## Comment corriger

1. Repérez la couleur du texte et la couleur réelle de l'arrière-plan situé derrière, y compris toute superposition.
2. Foncez le texte ou éclaircissez l'arrière-plan (ou l'inverse avec les thèmes sombres) jusqu'à ce que le rapport atteigne 4,5:1, ou 3:1 pour le texte de grande taille.
3. Vérifiez chaque état : le survol, le focus, les liens visités, les textes indicatifs et les messages d'erreur comptent tous dès qu'ils contiennent du texte.
4. Pour un texte sur une image, ajoutez derrière le texte un fond uni ou semi-opaque, plutôt que de compter sur une partie de la photo qui se trouve être sombre.
5. Mettez à jour les jetons de couleur de votre système de design, pour que la correction s'applique partout à la fois.
6. Visez un peu au-dessus du minimum ; l'arrondi et l'anticrénelage peuvent faire paraître les polices fines plus claires que ne l'indiquent les chiffres.

## Exemples

```html incorrect
<p style="color: #999999; background: #ffffff;">Retours gratuits sous 30 jours.</p>
<button style="color: #ffffff; background: #7fb2f0;">Continuer</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Retours gratuits sous 30 jours.</p>
<button style="color: #ffffff; background: #1f5fae;">Continuer</button>
```
