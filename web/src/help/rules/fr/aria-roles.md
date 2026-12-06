---
title: N'utiliser que des valeurs de rôle ARIA valides
criteria: 4.1.2
---

## Ce que cela signifie

Un élément a un attribut `role` dont la valeur n'est pas un rôle ARIA réel et utilisable. Il peut s'agir d'une faute de frappe (`navgation`), d'une valeur inventée (`nav`, `card`, `tooltip-trigger`) ou d'un rôle abstrait. Les rôles abstraits comme `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` et `composite` n'existent que pour organiser la spécification ; les auteurs ne doivent pas les placer sur des éléments.

Les navigateurs ignorent les valeurs de rôle qu'ils ne reconnaissent pas. Si aucune des valeurs de l'attribut n'est valide, l'élément revient à son rôle natif, ou à aucun rôle significatif pour un `<div>` ou un `<span>`. L'auteur voulait probablement une région (landmark), un composant ou une autre structure, et les utilisateurs de technologies d'assistance ne l'obtiennent jamais.

La vérification confirme que chaque valeur de rôle est un rôle valide et non abstrait. Elle ne peut pas dire si le rôle choisi est le bon pour l'élément : cela demande toujours du discernement.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui perdent les régions servant à la navigation ou entendent des composants d'interface sans le rôle prévu.
- Les utilisateurs d'afficheur braille, qui reçoivent les mêmes informations manquantes.
- Les utilisateurs de commande vocale, dont les commandes dépendent du type de composant d'interface qu'est un élément.

## Comment corriger

1. Vérifiez l'orthographe à l'aide de la liste des rôles de la spécification ARIA. Les valeurs de rôle s'écrivent en minuscules.
2. Remplacez les valeurs inventées ou abstraites par le rôle concret dont vous avez besoin, comme `navigation`, `button` ou `tabpanel`.
3. Mieux encore, utilisez l'élément natif qui possède déjà ce rôle : `<nav>`, `<button>`, `<main>`, `<header>`, etc.
4. Si la valeur ne servait que de point d'accroche pour les styles ou les scripts, déplacez-la dans une classe ou un attribut de données.
5. Si vous indiquez plusieurs rôles de repli, assurez-vous qu'au moins le premier est valide et largement pris en charge.

## Exemples

```html incorrect
<div role="nav">
  <a href="/">Accueil</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Commentaire"></div>
```

```html correct
<nav>
  <a href="/">Accueil</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Commentaire"></div>
```
