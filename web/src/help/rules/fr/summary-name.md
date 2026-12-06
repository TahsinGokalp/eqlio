---
title: Donner un texte visible au résumé de chaque section dépliable
criteria: 4.1.2
---

## Ce que cela signifie

Un élément `<summary>`, le titre cliquable d'une section `<details>`, n'a aucun texte que les technologies d'assistance puissent lire. Il peut ne contenir qu'une icône, une image sans alternative textuelle, ou rien du tout.

Le `<summary>` fonctionne comme un bouton qui ouvre et ferme la section. Sans nom, un lecteur d'écran annonce un composant dépliable mais ne peut pas dire ce qu'il ouvre ; l'utilisateur doit donc ouvrir chaque section pour découvrir ce qu'elle contient.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui entendent un composant d'interface sans nom.
- Les utilisateurs de la commande vocale, qui n'ont rien à prononcer pour activer le composant.
- Les personnes voyantes, lorsqu'elles ne voient qu'une icône sans explication.

## Comment corriger

1. Placez dans le `<summary>` un texte court et visible qui dit ce que contient la section, comme « Frais de livraison ».
2. Si le `<summary>` contient une image, donnez-lui une alternative textuelle, par exemple un `alt` sur `<img>`.
3. Si une icône n'est qu'une décoration à côté du texte, masquez-la avec `aria-hidden="true"`.
4. Seulement lorsqu'un texte visible est impossible, ajoutez `aria-label` au `<summary>` ; un texte visible est plus clair pour tout le monde.
5. Assurez-vous que chaque résumé de la page est distinct, pour que l'on puisse différencier les sections.

La vérification peut dire si le `<summary>` a un nom. C'est à une personne de juger si ce nom décrit le contenu masqué.

## Exemples

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>La livraison est gratuite pour les commandes de plus de 50 euros.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Frais de livraison</summary>
  <p>La livraison est gratuite pour les commandes de plus de 50 euros.</p>
</details>
```
