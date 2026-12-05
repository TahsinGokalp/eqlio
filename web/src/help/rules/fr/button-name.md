---
title: Donner un nom accessible à chaque bouton
criteria: 4.1.2
---

## Ce que cela signifie

Un élément `<button>`, ou un élément avec `role="button"`, n'a pas de nom accessible. Les technologies d'assistance l'annoncent seulement comme « bouton » : les utilisateurs ne peuvent pas savoir ce qu'il fait avant d'appuyer dessus.

C'est fréquent avec les boutons-icônes : une croix de fermeture dessinée en SVG, une icône de menu « hamburger », ou un bouton dont le seul contenu est une image sans texte `alt`. Cela arrive aussi lorsque l'étiquette existe mais est masquée avec `aria-hidden="true"` ou `display: none`.

La vérification automatique trouve les boutons sans aucun nom. Elle ne peut pas juger si un nom a du sens ; « Cliquer », « Bouton » ou « Icône » passent la vérification mais n'apprennent rien aux utilisateurs. Lisez vous-même les noms.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent « bouton » sans aucune indication de son action.
- Les utilisateurs de commande vocale, qui ont besoin d'un nom à prononcer pour appuyer sur le bouton.
- Les personnes qui utilisent la liste des composants d'interface du navigateur pour se déplacer dans une page, où les boutons sans nom paraissent tous identiques.

## Comment corriger

1. Placez un texte visible dans le bouton chaque fois que possible. Cela aide tout le monde, pas seulement les utilisateurs de technologies d'assistance.
2. Pour un bouton composé uniquement d'une icône, ajoutez un `aria-label` décrivant l'action (« Fermer », « Ouvrir le menu »), ou incluez un texte masqué visuellement, et placez `aria-hidden="true"` sur l'icône décorative.
3. Si le bouton contient une `<img>`, donnez à l'image un `alt` qui décrit l'action.
4. Pour `<input type="button">` ou `<input type="submit">`, renseignez l'attribut `value`.
5. Nommez l'action, pas l'icône : « Rechercher », et non « Loupe ».
6. Quand plusieurs boutons font des choses similaires, rendez chaque nom distinct, par exemple « Retirer la tasse bleue » au lieu de cinq boutons « Retirer ».

## Exemples

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Fermer"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Rechercher"></button>
```
