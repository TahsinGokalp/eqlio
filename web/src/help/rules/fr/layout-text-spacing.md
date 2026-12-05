---
title: Garder le texte lisible avec un espacement plus large
criteria: 1.4.12
---

## Ce que cela signifie

Certaines personnes lisent plus facilement avec plus d'espace entre les lignes, les paragraphes, les lettres et les mots, et le règlent avec une extension de navigateur ou leur propre feuille de style. La page ne doit alors pas perdre de contenu : aucun texte ne doit être coupé, et aucun texte ne doit en chevaucher un autre.

Pendant l'analyse, un vrai navigateur applique à chaque élément l'espacement indiqué par le critère de succès : hauteur de ligne de 1,5 fois la taille de police, espace après les paragraphes de 2 fois la taille de police, espacement des lettres de 0,12 fois et espacement des mots de 0,16 fois. La vérification compare le texte avant et après. Elle signale un échec pour chaque boîte au débordement masqué qui coupe désormais un texte qu'elle affichait entièrement auparavant, généralement une boîte de hauteur ou de largeur fixe.

Le texte raccourci par des points de suspension ou une limite de lignes, et le texte qui chevauche désormais un autre texte, sont laissés à examiner : le texte complet peut être disponible ailleurs, ou le chevauchement peut être voulu. La vérification examine la page telle qu'elle se charge ; vérifiez manuellement les menus, les boîtes de dialogue et les infobulles.

## Qui est concerné

- Les personnes dyslexiques ou malvoyantes qui ont besoin de plus d'espace pour lire.
- Les personnes qui utilisent leurs propres feuilles de style ou des outils de lecture.

## Comment corriger

1. Ne donnez pas de `height` fixe aux boîtes qui contiennent du texte ; utilisez `min-height` ou laissez-les s'agrandir.
2. Évitez `overflow: hidden` sur les boîtes qui contiennent du texte, sauf si le texte est affiché entièrement d'une autre manière.
3. Dimensionnez les boutons, les onglets et les étiquettes avec une marge intérieure plutôt qu'avec des largeurs et des hauteurs fixes.
4. Prévoyez de la place pour des lignes plus longues dans la navigation et les cartes, par exemple en permettant aux éléments de passer à la ligne.
5. Testez avec un bookmarklet ou une extension d'espacement du texte et vérifiez que tout le texte reste visible.

## Exemples

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
