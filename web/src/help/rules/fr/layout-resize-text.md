---
title: Garder le texte entier quand la page est zoomée à 200 %
criteria: 1.4.4
---

## Ce que cela signifie

Les personnes malvoyantes zooment sur les pages pour agrandir le texte. À 200 % de zoom, tout le texte doit encore être présent : aucune partie ne doit être coupée, masquée derrière un autre contenu ou chevaucher un autre texte.

Pendant l'analyse, un vrai navigateur met en page la page comme à 200 % de zoom, avec une fenêtre d'affichage deux fois moins large et deux fois moins haute en pixels CSS, comme le fait un navigateur. La vérification compare le texte avant et après. Elle signale un échec pour chaque boîte au débordement masqué qui coupe désormais un texte qu'elle affichait entièrement auparavant, généralement une boîte de hauteur ou de largeur fixe qui ne contient plus son texte.

Le texte raccourci par des points de suspension ou une limite de lignes, et le texte qui chevauche désormais un autre texte, sont laissés à examiner. Lorsque la première taille d'écran de l'analyse est inférieure à 640 pixels, la vérification ne s'exécute pas : la moitié serait plus étroite que les 320 pixels déjà couverts par la vérification de la redistribution. La vérification ne teste pas le zoom du texte seul, que proposent certains navigateurs ; essayez-le manuellement.

## Qui est concerné

- Les personnes malvoyantes qui zooment sur la page pour la lire.
- Les personnes âgées qui préfèrent un texte plus grand.
- Les personnes qui lisent sur des écrans petits ou éloignés.

## Comment corriger

1. Utilisez des unités relatives (`rem`, `em`, `%`) pour les tailles de police et pour les boîtes qui contiennent du texte.
2. Ne donnez pas aux boîtes qui contiennent du texte une `height` ou une `width` fixe avec `overflow: hidden`.
3. Permettez à la navigation et aux barres d'outils de passer à la ligne ou de se replier dans un menu aux petites largeurs.
4. N'empêchez pas le zoom avec `maximum-scale` ou `user-scalable=no` dans l'élément meta viewport.
5. Zoomez la page à 200 % dans un navigateur et vérifiez que tout le texte s'affiche entièrement.

## Exemples

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
