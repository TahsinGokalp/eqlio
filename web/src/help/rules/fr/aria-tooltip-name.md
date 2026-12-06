---
title: Donner un texte lisible à chaque infobulle
criteria: 4.1.2
---

## Ce que cela signifie

Un élément avec `role="tooltip"` n'a pas de nom accessible. Une infobulle n'existe que pour contenir un court texte : lorsqu'elle est vide, ou que son contenu est masqué aux technologies d'assistance, l'information supplémentaire qu'elle devait apporter n'atteint jamais les utilisateurs de lecteur d'écran.

Les infobulles sont souvent remplies par un script juste avant d'apparaître, ou ne contiennent qu'une icône. Si la vérification s'exécute pendant que l'infobulle est vide, ou si le texte se trouve à un endroit inaccessible aux technologies d'assistance, elle signale ce problème.

La vérification peut détecter que l'infobulle n'a pas de nom. Elle ne peut pas dire si le composant d'interface qui ouvre l'infobulle y fait réellement référence, ni si le texte est utile ; examinez ces points manuellement.

## Qui est concerné

- Les utilisateurs de lecteur d'écran, qui manquent les indications, les raccourcis clavier ou les instructions de champ que les utilisateurs voyants voient au survol.
- Les utilisateurs du clavier qui comptent sur leur technologie d'assistance pour lire l'infobulle lorsqu'un composant d'interface reçoit le focus.
- Les personnes ayant un handicap cognitif, à qui l'explication supplémentaire profite lorsqu'elle est à la fois visible et annoncée.

## Comment corriger

1. Placez le texte de l'infobulle dans l'élément avec `role="tooltip"`. Un simple contenu textuel est la source de nom la plus fiable.
2. Si l'infobulle doit rester visuellement compacte, vous pouvez utiliser `aria-label` ou `aria-labelledby` à la place, mais un simple contenu textuel est généralement préférable.
3. Ne placez pas `aria-hidden="true"` sur l'infobulle ni sur son texte.
4. Reliez l'infobulle au composant d'interface qu'elle décrit avec `aria-describedby` sur ce composant, pointant vers l'`id` de l'infobulle. Sinon, le texte a un nom mais n'est jamais annoncé au bon moment.
5. Si votre script remplit l'infobulle plus tard, assurez-vous qu'elle ne reste jamais vide dans la page ; retirez-la ou laissez le texte en place.
6. Réservez les infobulles à de courtes indications non essentielles. Les informations nécessaires pour accomplir une tâche ont leur place dans la page elle-même.

## Exemples

```html incorrect
<button aria-describedby="tip-save">Enregistrer</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Enregistrer</button>
<div role="tooltip" id="tip-save">Enregistre un brouillon. Appuyez sur Ctrl+S pour enregistrer à tout moment.</div>
```
