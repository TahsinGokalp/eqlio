---
title: Donner au texte un contraste plus fort avec son arrière-plan
criteria: 1.4.6
---

## Ce que cela signifie

La couleur de ce texte et celle de son arrière-plan ne sont pas assez éloignées pour le niveau AAA. Le niveau AA demande un rapport de contraste d'au moins 4,5:1 pour le texte normal et de 3:1 pour le texte de grande taille ; le niveau AAA demande au moins 7:1 pour le texte normal et 4,5:1 pour le texte de grande taille. Est considéré comme grand un texte de 24 pixels CSS ou plus, ou d'environ 18,7 pixels ou plus en gras.

Un texte qui satisfait le niveau AA mais pas le niveau AAA est lisible pour beaucoup de personnes, mais plus difficile à lire pour les personnes dont la sensibilité au contraste est plus faible, par exemple de nombreuses personnes malvoyantes.

La vérification automatique calcule le rapport à partir des couleurs calculées. Elle ne peut pas toujours déterminer l'arrière-plan : un texte sur une image, un dégradé, un calque semi-transparent ou un pseudo-élément peut être signalé comme à examiner plutôt que comme conforme ou non conforme. Vérifiez-les à l'œil avec une pipette de couleur. Les composants d'interface désactivés, les logos et le texte purement décoratif ne sont pas concernés.

Il s'agit d'un critère de niveau AAA. Les WCAG ne recommandent pas d'exiger le niveau AAA comme politique générale pour des sites entiers, et les résultats de cette règle ne modifient pas le score.

## Qui est concerné

- Les personnes malvoyantes, qui ont besoin d'un contraste élevé pour distinguer les lettres.
- Les personnes ayant un trouble de la vision des couleurs, pour qui certaines paires de couleurs paraissent plus proches que pour d'autres.
- Les personnes âgées, dont la sensibilité au contraste diminue souvent avec l'âge.
- Toute personne qui lit en pleine lumière ou sur un écran sombre ou de faible qualité.

## Comment corriger

1. Repérez la couleur du texte et la couleur réelle de l'arrière-plan situé derrière, y compris toute superposition.
2. Foncez le texte ou éclaircissez l'arrière-plan (ou l'inverse avec les thèmes sombres) jusqu'à ce que le rapport atteigne 7:1, ou 4,5:1 pour le texte de grande taille.
3. Vérifiez chaque état : le survol, le focus, les liens visités, les textes indicatifs et les messages d'erreur comptent aussi dès qu'ils contiennent du texte.
4. Pour un texte sur une image, ajoutez derrière le texte un fond uni ou semi-opaque.
5. Mettez à jour les variables de couleur de votre système de design, pour que la correction s'applique partout à la fois.

## Exemples

```html incorrect
<p style="color: #767676; background: #ffffff;">Retours gratuits sous 30 jours.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Retours gratuits sous 30 jours.</p>
```
