---
title: Permettre au focus clavier de quitter chaque partie de la page
criteria: 2.1.2
---

## Ce que cela signifie

Les utilisateurs du clavier doivent pouvoir faire entrer le focus dans une partie de la page puis l'en faire sortir avec le seul clavier. Un piège au clavier est un endroit où le focus reste bloqué : Tab ramène sans cesse au même élément, ou tourne en boucle dans le même groupe d'éléments, et aucune touche ne permet d'en sortir. Les lecteurs multimédias intégrés, les éditeurs et les boîtes de dialogue mal conçues en sont des causes fréquentes.

Pendant l'analyse, un vrai navigateur parcourt la page avec la touche Tab et, lorsque le focus n'avance plus, essaie Échap. La vérification signale un échec lorsque Tab maintient le focus sur un seul élément, ou le fait tourner en boucle dans une partie de la page qui ne contient ni bouton ni lien, et qu'Échap ne le libère pas. Elle signale la partie à examiner lorsque le focus tourne en boucle dans une partie qui contient des boutons ou des liens et qu'Échap ne le libère pas, car l'un d'eux peut la fermer, comme le bouton de fermeture d'une boîte de dialogue.

La vérification n'utilise que Tab et Échap. Un composant peut se quitter d'une autre manière documentée, et une personne doit décider si cette manière est claire pour les utilisateurs. Vérifiez les parties signalées au clavier.

## Qui est concerné

- Les utilisateurs du clavier, qui ne peuvent pas atteindre le reste de la page et doivent parfois la recharger ou abandonner.
- Les utilisateurs de lecteurs d'écran, qui parcourent la page au clavier.
- Les personnes qui utilisent des contacteurs ou d'autres modes de saisie semblables au clavier.

## Comment corriger

1. Permettez à Tab et à Maj+Tab de faire sortir le focus de chaque composant, y compris des lecteurs multimédias intégrés et des éditeurs de texte.
2. Si un composant a besoin de Tab pour lui-même, indiquez aux utilisateurs avant qu'ils y entrent comment en sortir, et faites en sorte que cette manière fonctionne.
3. Les boîtes de dialogue qui gardent le focus à l'intérieur tant qu'elles sont ouvertes doivent se fermer avec Échap et avec un bouton de fermeture visible.
4. Lorsqu'une boîte de dialogue se ferme, ramenez le focus sur l'élément qui l'a ouverte.
5. Parcourez toute la page avec Tab et Maj+Tab et vérifiez que vous pouvez toujours avancer.

## Exemples

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Modifier l'adresse</h2>
  …
  <button type="button" onclick="closeDialog()">Fermer</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
