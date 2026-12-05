---
title: Donner une alternative textuelle aux images SVG
criteria: 1.1.1
---

## Ce que cela signifie

Un élément `<svg>` a `role="img"` (ou un rôle d'image similaire) mais pas d'alternative textuelle. Il n'a pas d'enfant `<title>`, ni `aria-label`, ni `aria-labelledby`. Le rôle indique aux technologies d'assistance de traiter le dessin comme une seule image ; un lecteur d'écran annonce donc « image » sans rien qui dise ce qu'elle montre.

Le SVG intégré sert pour les logos, les icônes, les graphiques et les illustrations. Si le dessin a un sens, ce sens doit être disponible sous forme de texte.

## Qui est concerné

- Les personnes aveugles et malvoyantes qui utilisent un lecteur d'écran ou un afficheur braille.
- Les utilisateurs de la commande vocale, lorsque le SVG est le seul contenu d'un lien ou d'un bouton.
- Les personnes qui utilisent des outils lisant le contenu de la page à voix haute.

## Comment corriger

1. Ajoutez un `<title>` comme premier enfant du `<svg>` avec une courte description, ou ajoutez `aria-label` au `<svg>`.
2. Si une légende visible le décrit déjà, faites pointer `aria-labelledby` vers l'`id` de la légende.
3. Pour un graphique ou un schéma, gardez un nom court et donnez tous les détails dans un texte voisin ou un tableau.
4. Si le SVG est décoratif ou répète un texte visible à côté de lui, retirez `role="img"` et ajoutez plutôt `aria-hidden="true"`.
5. Dans un lien ou un bouton, le nom doit décrire l'action, comme « Rechercher », et non la forme, comme « Loupe ».

La vérification peut dire qu'un nom est présent. Elle ne peut pas dire si ce nom correspond à l'image ; une personne doit en juger.

## Exemples

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Avertissement</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
