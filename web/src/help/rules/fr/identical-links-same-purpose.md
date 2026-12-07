---
title: Faire mener les liens de même nom au même endroit
criteria: 2.4.9
---

## Ce que cela signifie

La page contient plusieurs liens de même nom accessible qui mènent à des endroits différents, ou des liens de même nom dont la fonction diffère. Le niveau AAA demande que la fonction de chaque lien puisse être comprise à partir du seul texte du lien, sans la phrase, le paragraphe ou l'élément de liste qui l'entoure.

Beaucoup d'utilisateurs de lecteurs d'écran parcourent une page en affichant la liste de tous ses liens. Dans cette liste, « Lire la suite », « Détails » ou « Cliquez ici » apparaissent plusieurs fois sans contexte, et personne ne peut savoir lequel choisir.

La vérification automatique compare les liens qui portent le même nom et demande à une personne d'examiner ceux qui mènent à des adresses différentes. Savoir si deux adresses désignent vraiment la même ressource, et si un nom décrit assez bien son lien, doit être jugé par une personne.

Il s'agit d'un critère de niveau AAA. Les WCAG ne recommandent pas d'exiger le niveau AAA comme politique générale pour des sites entiers, et les résultats de cette règle ne modifient pas le score.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran qui naviguent avec la liste des liens ou passent d'un lien à l'autre.
- Les utilisateurs de la commande vocale, qui prononcent le texte du lien pour le suivre.
- Les personnes ayant un handicap cognitif, à qui un texte de lien compréhensible à lui seul est utile.

## Comment corriger

1. Écrivez un texte de lien qui dit où mène le lien ou ce qu'il fait, par exemple « En savoir plus sur notre politique de retour ».
2. Si le texte visible doit rester court, ajoutez les mots manquants dans le lien lui-même, par exemple avec un texte masqué visuellement dans le lien.
3. Donnez le même nom aux liens qui mènent au même endroit, et des noms différents aux liens qui mènent à des endroits différents.
4. Évitez les noms génériques comme « Cliquez ici », « Plus » et « Détails » employés seuls.

## Exemples

```html incorrect
<h2>Retours</h2>
<p>Vous pouvez retourner vos articles sous 30 jours. <a href="/returns">Lire la suite</a></p>
<h2>Livraison</h2>
<p>Nous livrons en deux jours ouvrés. <a href="/delivery">Lire la suite</a></p>
```

```html correct
<h2>Retours</h2>
<p>Vous pouvez retourner vos articles sous 30 jours. <a href="/returns">En savoir plus sur les retours</a></p>
<h2>Livraison</h2>
<p>Nous livrons en deux jours ouvrés. <a href="/delivery">En savoir plus sur la livraison</a></p>
```
