---
title: Inclure le texte visible dans le nom accessible du composant
criteria: 2.5.3
---

## Ce que cela signifie

Un lien, un bouton ou un autre composant d'interface affiche du texte à l'écran, mais son nom accessible ne contient pas ce texte. Cela arrive généralement lorsqu'un `aria-label` ou un `aria-labelledby` remplace les mots visibles par autre chose. Par exemple, un bouton affiche « Envoyer » à l'écran mais porte `aria-label="Valider le formulaire"`.

Les utilisateurs de la reconnaissance vocale activent les composants en prononçant ce qu'ils voient : « cliquer sur Envoyer ». Si « Envoyer » ne fait pas partie du nom, la commande échoue ou le logiciel doit recourir à des méthodes plus lentes, comme des numéros superposés. Les utilisateurs de lecteurs d'écran qui voient l'écran sont aussi déroutés lorsqu'ils entendent autre chose que ce qui est affiché.

La vérification compare le texte visible avec le nom accessible et signale les cas où le texte visible manque dans le nom. Elle ne sait pas toujours traiter les icônes, les abréviations ou les symboles qui se prononcent différemment ; les cas limites doivent donc être jugés par une personne.

## Qui est concerné

- Les personnes qui commandent l'ordinateur à la voix, souvent en raison d'un handicap moteur ou de troubles musculosquelettiques.
- Les utilisateurs de lecteurs d'écran qui voient en partie, qui entendent un intitulé et en voient un autre.
- Les personnes ayant un handicap cognitif, pour qui des intitulés discordants ajoutent de la confusion.

## Comment corriger

1. Faites commencer le nom accessible par le texte visible, mot pour mot. « Envoyer » peut devenir « Envoyer le message », mais pas « Valider ».
2. Si un contexte supplémentaire est nécessaire, ajoutez-le après les mots visibles, ou placez-le dans un texte masqué visuellement à côté d'eux, plutôt que de remplacer tout le nom.
3. Supprimez `aria-label` lorsque le texte visible seul est déjà un bon nom ; l'élément tire alors son nom de son contenu.
4. Gardez le même ordre des mots et la même orthographe. La ponctuation et la casse comptent peu, mais changer les mots compte.
5. Traitez à part le texte qui n'est qu'une icône ou un symbole ; la règle s'applique surtout aux vrais mots affichés à l'écran.

## Exemples

```html incorrect
<button aria-label="Valider le formulaire">Envoyer</button>
<a href="/news" aria-label="Dernières mises à jour">Lire plus d'actualités</a>
```

```html correct
<button>Envoyer</button>
<a href="/news" aria-label="Lire plus d'actualités sur les nouveaux produits">Lire plus d'actualités</a>
```
