---
title: N'utiliser que des noms d'attributs ARIA existants
criteria: 4.1.2
---

## Ce que cela signifie

Un élément a un attribut qui commence par `aria-` mais qui n'est pas défini dans la spécification ARIA. Les navigateurs ne transmettent que les attributs qu'ils connaissent : un attribut mal orthographié ou inventé est donc ignoré sans avertissement. L'état ou la relation qu'il devait décrire n'atteint jamais les technologies d'assistance.

Dans la plupart des cas, il s'agit de fautes de frappe (`aria-lable`, `aria-labeledby` avec un seul « l »), de noms inventés copiés d'un projet à l'autre, ou d'attributs issus d'un ancien brouillon de la spécification. Parfois, une bibliothèque de composants utilise le préfixe `aria-` pour ses propres réglages, ce qui a le même effet.

La vérification automatique compare chaque nom d'attribut `aria-` à la liste de la spécification. Elle ne peut pas deviner ce que vous vouliez écrire : c'est à vous de décider quel attribut réel doit le remplacer, le cas échéant.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui manquent le nom, l'état ou la description que l'attribut devait fournir.
- Les utilisateurs de commande vocale, lorsque l'attribut erroné devait donner son nom à un composant d'interface.
- Les développeurs qui maintiennent la page, qui peuvent croire l'élément accessible parce qu'un attribut ARIA est présent.

## Comment corriger

1. Examinez chaque attribut signalé et trouvez le nom correct. Les corrections courantes sont `aria-label`, `aria-labelledby` (avec deux « l »), `aria-describedby` et `aria-expanded`.
2. Si l'attribut n'est pas du tout destiné aux technologies d'assistance, renommez-le en attribut `data-`, par exemple `data-tooltip-position`.
3. Si aucun attribut réel ne correspond à votre besoin, cherchez un élément HTML natif ou un autre rôle ARIA plutôt que d'en inventer un.
4. Après le renommage, vérifiez que la valeur est valide pour l'attribut corrigé et que l'attribut est autorisé pour le rôle de l'élément.
5. Surveillez ce problème dans les gabarits et les composants partagés, où une seule faute de frappe peut se répéter sur de nombreuses pages.

## Exemples

```html incorrect
<input type="search" aria-lable="Rechercher des produits">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Fermer la boîte de dialogue</span>
```

```html correct
<input type="search" aria-label="Rechercher des produits">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Fermer la boîte de dialogue</span>
```
