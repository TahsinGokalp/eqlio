---
title: Donner à chaque lien un texte qui dit où il mène
criteria: 2.4.4, 4.1.2
---

## Ce que cela signifie

Un lien n'a pas de nom accessible. Il peut ne contenir qu'une image sans texte `alt`, une police d'icônes ou un SVG sans étiquette, ou rien du tout. Un lecteur d'écran annonce alors « lien » et parfois l'adresse, et l'utilisateur n'a aucun moyen de savoir où il mène.

Les liens sont l'un des principaux moyens de se déplacer dans un site. Les utilisateurs de lecteurs d'écran affichent souvent la liste de tous les liens d'une page et en choisissent un ; le nom de chaque lien doit donc avoir un sens, idéalement même hors contexte.

La vérification peut trouver les liens sans aucun nom. Elle ne peut pas juger si un nom comme « Cliquez ici » ou « Plus » est assez clair ; ces liens passent la vérification mais doivent être relus par une personne, surtout lorsque plusieurs liens de la page partagent le même texte vague.

## Qui est concerné

- Les utilisateurs de lecteurs d'écran, qui n'entendent rien d'utile lorsqu'ils arrivent sur le lien.
- Les utilisateurs de la commande vocale, qui ont besoin d'un nom à prononcer pour suivre le lien.
- Les utilisateurs du clavier malvoyants, qui peuvent zoomer et ne voir qu'une partie du contexte autour d'un lien.
- Les personnes ayant un handicap cognitif, à qui un texte de lien indiquant clairement la destination est utile.

## Comment corriger

1. Placez un texte descriptif dans l'élément `<a>` : « Télécharger le rapport annuel 2024 » plutôt que « Télécharger ».
2. Pour un lien image, donnez à l'`<img>` un `alt` qui décrit la destination ou l'action.
3. Pour un lien icône, ajoutez un texte masqué visuellement dans le lien, ou un `aria-label` sur le `<a>`, et masquez l'icône elle-même avec `aria-hidden="true"`.
4. Évitez plusieurs liens portant le même texte qui mènent à des endroits différents. Rendez chacun précis, ou ajoutez un contexte qui fait partie du nom.
5. Supprimez les éléments `<a>` vides restés de gabarits ou d'ancres.
6. Assurez-vous que le lien a un `href` ; un `<a>` sans `href` n'est pas un lien.

## Exemples

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Votre compte"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Accueil de la Bibliothèque du Lac"></a>
```
