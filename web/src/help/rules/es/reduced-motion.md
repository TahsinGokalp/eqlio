---
title: Detener las animaciones cuando se pide reducir el movimiento
criteria: 2.2.2, 2.3.3
---

## Qué significa

Muchas personas activan el ajuste de movimiento reducido en su sistema operativo o en su navegador, porque el contenido en movimiento las distrae o les produce mareos. Las páginas pueden leer este ajuste con la característica de medios `prefers-reduced-motion`. El contenido que se mueve por sí solo durante más de cinco segundos debe poder pausarse, detenerse u ocultarse, y el movimiento que inicia una interacción debería poder desactivarse.

Esta comprobación solo se ejecuta cuando el proyecto activa el modo de movimiento reducido. Durante el análisis, un navegador real carga la página y después activa `prefers-reduced-motion: reduce` sin volver a cargarla. La comprobación informa de las animaciones CSS y las Web Animations que siguen ejecutándose de forma indefinida o durante más de cinco segundos más. También observa la página durante unos 1,5 segundos e informa de los elementos que siguen moviéndose dentro de un elemento padre que permanece quieto, o que aparecen y desaparecen con un fundido, como una cinta de noticias o un carrusel que mueve un script.

Todos los resultados se marcan para revisión; ninguno se informa como fallo. Un botón para pausar o detener también cumple el criterio de conformidad 2.2.2 aunque la página ignore el ajuste, y 2.3.3 es un criterio de nivel AAA. Como el ajuste se activa después de cargar la página, un script que solo lo lee al cargarse se considera que lo ignora. Los videos se revisan en las comprobaciones de medios, no en esta regla.

## A quién afecta

- Las personas con trastornos vestibulares, que pueden sentir vértigo o náuseas cuando el contenido se mueve, se amplía o se desliza.
- Las personas con dificultades de atención o de lectura, que no logran concentrarse en el texto mientras algo se mueve a su lado.
- Las personas con migraña, en quienes el movimiento puede desencadenar una crisis.

## Cómo corregirlo

1. Ponga las animaciones que no sean esenciales dentro de `@media (prefers-reduced-motion: no-preference)`, o desactívelas dentro de `@media (prefers-reduced-motion: reduce)`.
2. En los scripts, consulte `matchMedia('(prefers-reduced-motion: reduce)')` antes de iniciar un movimiento y escuche su evento `change`, para que el movimiento también se detenga cuando el ajuste cambie más tarde.
3. Dé a los carruseles, las cintas de noticias y otros contenidos que se mueven durante más de cinco segundos un botón visible para pausarlos o detenerlos.
4. Active usted mismo el ajuste de movimiento reducido y compruebe que nada sigue moviéndose en la página.

## Ejemplos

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
