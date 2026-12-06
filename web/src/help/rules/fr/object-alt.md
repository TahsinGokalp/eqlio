---
title: Donner une alternative textuelle aux objets intégrés
criteria: 1.1.1
---

## Ce que cela signifie

Un élément `<object>` n'a pas d'alternative textuelle. Il n'a ni `aria-label`, ni `aria-labelledby`, ni `title`, et aucun contenu de remplacement lisible entre ses balises. Un lecteur d'écran peut seulement dire que quelque chose est intégré, pas ce que c'est.

`<object>` sert à intégrer des contenus comme des PDF, des images, des fichiers SVG ou d'anciens contenus de plugins. Quoi qu'il affiche, les personnes qui ne peuvent pas le voir, ou dont le navigateur ne peut pas l'afficher, doivent savoir ce qu'il contient et comment y accéder autrement.

## Qui est concerné

- Les personnes aveugles et malvoyantes qui utilisent un lecteur d'écran ou un afficheur braille.
- Les personnes dont le navigateur ou l'appareil ne peut pas afficher le contenu intégré.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom pour désigner le contenu.

## Comment corriger

1. Donnez à l'`<object>` un nom court avec `aria-label`, ou faites pointer `aria-labelledby` vers un titre ou une légende visible.
2. Placez un contenu de remplacement entre les balises d'ouverture et de fermeture, comme une phrase qui décrit le contenu et un lien pour le télécharger. Les navigateurs l'affichent lorsqu'ils ne peuvent pas afficher l'objet.
3. Pour un document intégré, proposez aussi un lien direct, pour que chacun puisse l'ouvrir dans l'outil qui lui convient.
4. Si l'objet est purement décoratif, donnez-lui `role="presentation"` ou `role="none"` pour qu'il soit ignoré ; c'est rare.
5. Lorsque c'est possible, utilisez plutôt un élément plus adapté : `<img>` avec `alt` pour les images, `<video>` pour la vidéo.

La vérification peut dire qu'un nom ou un texte de remplacement existe. Une personne doit juger s'il décrit vraiment le contenu.

## Exemples

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Rapport annuel 2025">
  <p>Votre navigateur ne peut pas afficher ce PDF.
    <a href="/reports/annual-2025.pdf">Télécharger le rapport annuel 2025 (PDF, 2 Mo)</a>.</p>
</object>
```
