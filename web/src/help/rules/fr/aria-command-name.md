---
title: Donner un nom aux boutons, liens et éléments de menu personnalisés
criteria: 4.1.2
---

## Ce que cela signifie

Un élément avec `role="button"`, `role="link"` ou `role="menuitem"` n'a pas de nom accessible. Ce sont des composants d'interface personnalisés, construits à partir d'éléments comme `<div>` ou `<span>`. Comme ce ne sont pas des boutons ou des liens natifs, ils ne reçoivent un nom que de leur contenu textuel, de `aria-label`, de `aria-labelledby` ou de `title`, et ici aucune de ces sources ne fournit quoi que ce soit d'exploitable.

Une cause fréquente est un composant d'interface composé uniquement d'une icône : le contenu visible est un SVG ou un glyphe de police d'icônes, il n'y a donc aucun texte à lire pour les technologies d'assistance. Un lecteur d'écran annonce alors seulement « bouton » ou « lien », et l'utilisateur doit deviner ce qu'il fait.

La vérification peut trouver un composant d'interface sans nom. Elle ne peut pas dire si un nom qu'elle trouve est clair et exact : cela demande toujours un examen humain.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui entendent le rôle sans aucune indication de ce que fait le composant d'interface.
- Les utilisateurs de commande vocale, qui ne peuvent pas activer un composant d'interface qu'ils ne peuvent pas nommer.
- Les personnes qui utilisent la liste des liens et des boutons du navigateur ou de la technologie d'assistance pour se déplacer dans une page.

## Comment corriger

1. Si possible, remplacez le composant personnalisé par un `<button>` ou un `<a href>` natif. Ils apportent d'office la prise en charge du clavier et le bon rôle, mais ils ont toujours besoin d'un nom.
2. Si le composant d'interface a un texte visible, assurez-vous qu'il s'agit d'un vrai texte dans l'élément et qu'il n'est pas masqué aux technologies d'assistance.
3. Pour un composant d'interface composé uniquement d'une icône, ajoutez un `aria-label` qui dit ce qu'il fait (« Fermer », « Page suivante »), ou ajoutez à l'intérieur un texte masqué visuellement.
4. Si une étiquette visible existe déjà ailleurs, faites-y référence avec `aria-labelledby`.
5. Marquez l'icône décorative elle-même avec `aria-hidden="true"` pour qu'elle n'ajoute pas de bruit.
6. Utilisez comme nom l'action ou la destination, et non une description de l'icône : « Rechercher », et non « Loupe ».

## Exemples

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Fermer">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Aide</span>
```
