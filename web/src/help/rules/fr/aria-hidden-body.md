---
title: Ne pas masquer toute la page aux technologies d'assistance
criteria: 1.3.1, 4.1.2
---

## Ce que cela signifie

L'élément `<body>` porte `aria-hidden="true"`. Cet attribut retire un élément et tout son contenu de l'arbre d'accessibilité : placé sur le body, il masque donc la page entière. Les utilisateurs voyants continuent de tout voir et de tout utiliser, mais un lecteur d'écran ne trouve rien à lire, ou se comporte de façon imprévisible lorsque l'utilisateur atteint avec la touche Tab des composants d'interface censés ne pas exister.

Cela arrive souvent par accident. Les scripts de boîtes de dialogue et de menus placent parfois `aria-hidden` sur l'arrière-plan pour garder les utilisateurs de lecteur d'écran dans une boîte de dialogue ouverte, et un bogue, ou une boîte de dialogue placée parmi les enfants directs du body, peut finir par masquer le body lui-même. Parfois, l'attribut reste en place après la fermeture de la boîte de dialogue.

La vérification trouve l'attribut sur le body au moment où la page a été testée. S'il n'apparaît que dans certains états, testez aussi ces états.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui peuvent se retrouver face à une page vide ou sans aucun contenu.
- Les utilisateurs d'afficheur braille, pour la même raison.
- Les utilisateurs de commande vocale, dont les outils peuvent ne trouver aucun lien ni bouton à activer.

## Comment corriger

1. Retirez `aria-hidden` de `<body>`. Il n'y a aucun usage correct de cet attribut à cet endroit.
2. Si un script l'ajoute, trouvez le code (souvent une bibliothèque de fenêtre modale, de panneau latéral ou de menu) et modifiez-le pour qu'il cible le contenu situé derrière la boîte de dialogue, et non le body.
3. Pour garder le focus et la lecture dans une boîte de dialogue modale ouverte, envisagez l'attribut `inert` sur le contenu de la page hors de la boîte de dialogue, ou un `<dialog>` natif ouvert avec `showModal()`, qui s'en charge pour vous.
4. Placez les boîtes de dialogue hors du conteneur du contenu principal, pour que ce conteneur puisse être masqué ou rendu inerte sans affecter la boîte de dialogue.
5. Assurez-vous que tout ce que vous ajoutez à l'ouverture d'une boîte de dialogue est retiré à sa fermeture.

## Exemples

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Se connecter">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Se connecter">…</div>
</body>
```
