---
title: L'accessibilité pour les designers
summary: Contraste, taille des cibles, indicateur de focus, ne pas compter sur la couleur seule, et animations.
---

Beaucoup d'obstacles se décident avant la première ligne de code : dans les couleurs de la palette, la taille d'un bouton, l'apparence de l'état de focus ou une animation impossible à arrêter. Les corriger dans la maquette coûte bien moins cher que de les corriger plus tard dans chaque composant. Ce guide présente ce qu'il faut régler dans la maquette et transmettre dans les spécifications. Chaque section renvoie aux règles qui le vérifient et aux critères de succès sur lesquels elles reposent.

## Donner assez de contraste au texte et aux composants

Le texte demande un rapport de contraste d'au moins 4,5:1 avec son arrière-plan ; le texte de grande taille (24 px, ou environ 18,7 px en gras) demande 3:1. Les bordures des champs et des boutons, les icônes porteuses de sens et l'indicateur de focus demandent 3:1 avec ce qui les entoure. Les textes indicatifs gris clair et le texte blanc sur une couleur de marque vive sont les échecs les plus fréquents.

- Vérifiez chaque paire de couleurs de texte et d'arrière-plan de la palette, dans chaque thème, avant que la palette soit figée. L'outil de contraste des couleurs d'Eqlio vérifie toute une palette d'un coup.
- Vérifiez un texte sur une image ou un dégradé à l'endroit le plus clair derrière lui, ou placez-le sur un fond uni.
- Les composants désactivés ne sont pas concernés, mais ils doivent rester reconnaissables comme des composants.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Prévoir des cibles assez grandes

Des composants petits et serrés sont difficiles à atteindre pour les personnes qui ont des tremblements, une dextérité réduite ou qui utilisent un téléphone. Chaque cible doit mesurer au moins 24 × 24 pixels CSS, ou avoir assez d'espace autour d'elle pour qu'un cercle de 24 pixels centré sur elle ne touche aucune autre cible. Visez 44 × 44 sur les écrans tactiles quand vous le pouvez.

- Rendez cliquable toute la ligne, la carte ou l'étiquette, pas seulement la petite icône ou le texte qu'elle contient.
- Laissez de l'espace entre les boutons-icônes des barres d'outils et entre les liens des listes denses.
- Les liens dans le corps du texte ne sont pas concernés, mais évitez d'aligner plusieurs liens courts sur une même ligne.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Concevoir un indicateur de focus bien visible

Les utilisateurs du clavier suivent le focus comme les utilisateurs de la souris suivent le pointeur. Si l'état de focus est supprimé ou change à peine, ils se perdent. Concevez l'état de focus en même temps que l'état de survol, pour chaque composant interactif, et veillez à ce que les en-têtes et bandeaux fixes ne le masquent jamais.

- Utilisez un contour plein d'au moins 2 px d'épaisseur, contrasté à 3:1 avec l'arrière-plan, légèrement décalé pour ne pas toucher l'élément.
- Ne comptez pas seulement sur un changement de couleur ou une ombre légère.
- Affichez-le au moins pour le focus clavier ; `:focus-visible` permet de ne pas l'afficher lors des clics de souris.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Ne pas compter sur la couleur seule

Environ un homme sur douze ne perçoit pas certaines couleurs comme la plupart des gens, et la couleur disparaît entièrement dans les modes de couleurs forcées et sur certains écrans. Tout ce que dit une couleur doit aussi être dit autrement : par un texte, une icône, un motif ou une forme.

- Soulignez les liens dans le corps du texte, ou distinguez-les du texte voisin par autre chose que la couleur.
- Signalez les erreurs, les champs obligatoires et les statuts par un texte ou une icône en plus de la couleur.
- Dans les graphiques, nommez directement les courbes et les segments ou utilisez des motifs, pas seulement une légende de couleurs.

```html incorrect
<p>Lisez d'abord nos <a href="/terms" style="color: #2563eb; text-decoration: none">conditions</a>.</p>
<span style="color: #dc2626">Échec</span>
```

```html correct
<p>Lisez d'abord nos <a href="/terms" style="color: #2563eb; text-decoration: underline">conditions</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Échec</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Laisser la mise en page se redistribuer et le texte s'agrandir

Pour lire, certaines personnes zooment à 200 % ou plus, agrandissent le texte ou augmentent son espacement. Une maquette qui ne fonctionne qu'à une seule taille masque du contenu ou le fait se chevaucher. Concevez pour un affichage de 320 px de large, et laissez les conteneurs grandir avec leur texte au lieu de fixer leur hauteur.

- À 320 px, le contenu ne défile que dans une seule direction ; les tableaux de données, cartes et schémas peuvent défiler horizontalement dans leur propre zone.
- Laissez de la place pour les textes traduits, qui peuvent être un tiers plus longs que l'anglais.
- Ne désactivez pas le zoom sur mobile.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Garder les animations sobres et sous le contrôle de l'utilisateur

Un contenu qui bouge, clignote ou défile détourne l'attention de la tâche, rend la lecture difficile aux personnes ayant des troubles de l'attention ou de la lecture, et les grands mouvements peuvent rendre malades les personnes ayant des troubles vestibulaires. Tout ce qui bouge seul plus de cinq secondes doit pouvoir être mis en pause, arrêté ou masqué, et rien ne doit clignoter plus de trois fois par seconde.

- Donnez aux carrousels et aux vidéos en lecture automatique un bouton de pause visible, et ne les lancez pas avec le son.
- Respectez le réglage de réduction des animations avec une variante plus calme, pas seulement une animation plus courte.
- Utilisez le mouvement pour expliquer un changement, pas pour décorer.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
