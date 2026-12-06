---
title: Arrêter les animations quand on demande moins de mouvement
criteria: 2.2.2, 2.3.3
---

## Ce que cela signifie

Beaucoup de personnes activent le réglage de mouvement réduit dans leur système d'exploitation ou leur navigateur, parce que les contenus en mouvement les distraient ou leur donnent la nausée. Les pages peuvent lire ce réglage avec la caractéristique média `prefers-reduced-motion`. Un contenu qui bouge de lui-même pendant plus de cinq secondes doit pouvoir être mis en pause, arrêté ou masqué, et un mouvement déclenché par une interaction devrait pouvoir être désactivé.

Cette vérification ne s'exécute que lorsque le projet active le mode « Mouvement réduit ». Pendant l'analyse, un vrai navigateur charge la page, puis active `prefers-reduced-motion: reduce` sans la recharger. La vérification signale les animations CSS et les Web Animations qui continuent indéfiniment ou encore plus de cinq secondes. Elle observe aussi la page pendant environ 1,5 seconde et signale les éléments qui bougent encore à l'intérieur d'un parent immobile, ou qui apparaissent et disparaissent en fondu, comme un bandeau défilant ou un carrousel animé par un script.

Chaque résultat est laissé à examiner, jamais signalé comme un échec. Un bouton de pause ou d'arrêt satisfait aussi le critère de succès 2.2.2 lorsque la page ignore le réglage, et 2.3.3 est un critère de niveau AAA. Comme le réglage est activé après le chargement de la page, un script qui ne le lit qu'au chargement est considéré comme l'ignorant. Les vidéos sont contrôlées par les vérifications des médias, pas par cette règle.

## Qui est concerné

- Les personnes ayant des troubles vestibulaires, qui peuvent avoir des vertiges ou la nausée quand un contenu bouge, zoome ou glisse.
- Les personnes ayant des troubles de l'attention ou de la lecture, qui ne parviennent pas à se concentrer sur le texte pendant que quelque chose bouge à côté.
- Les personnes migraineuses, chez qui le mouvement peut déclencher une crise.

## Comment corriger

1. Placez les animations non essentielles dans `@media (prefers-reduced-motion: no-preference)`, ou désactivez-les dans `@media (prefers-reduced-motion: reduce)`.
2. Dans les scripts, consultez `matchMedia('(prefers-reduced-motion: reduce)')` avant de lancer un mouvement, et écoutez son événement `change` pour que le mouvement s'arrête aussi quand le réglage change plus tard.
3. Donnez aux carrousels, aux bandeaux défilants et aux autres contenus qui bougent plus de cinq secondes un bouton visible pour les mettre en pause ou les arrêter.
4. Activez vous-même le réglage de mouvement réduit et vérifiez que plus rien ne bouge sur la page.

## Exemples

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
