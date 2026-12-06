---
title: Sustituir los mapas de imagen del lado del servidor por enlaces reales
criteria: 2.1.1
---

## Qué significa

Una imagen tiene el atributo `ismap` dentro de un enlace. Es un mapa de imagen del lado del servidor: cuando alguien hace clic en la imagen, el navegador envía las coordenadas del clic al servidor, que decide entonces adónde ir.

Como el destino depende de dónde cae el puntero del ratón, las zonas de la imagen no se pueden alcanzar ni elegir con el teclado. La tecnología de apoyo tampoco puede enumerar las zonas, porque la página no dice cuáles son ni adónde llevan.

## A quién afecta

- Los usuarios de teclado, que solo pueden seguir el enlace en su conjunto, sin elegir una zona.
- Los usuarios de lectores de pantalla, que no saben que las zonas existen.
- Los usuarios del control por voz y de pulsadores, que no pueden señalar una posición exacta.
- Las personas con temblores o con un control limitado de la motricidad fina, a quienes les cuesta acertar en zonas de clic pequeñas.

## Cómo corregirlo

1. Elimine el atributo `ismap` y el enlace que depende de él.
2. Sustitúyalo por un mapa de imagen del lado del cliente: un elemento `<map>` con un `<area>` por zona, cada uno con un `href` y un `alt` que nombre el destino. Asócielo a la imagen con `usemap`.
3. Mejor aún, ofrezca las opciones como una lista normal de enlaces junto a la imagen, o construya la imagen a partir de elementos enlazados por separado. Esto funciona en cualquier dispositivo.
4. Dé a la propia imagen una alternativa textual que describa lo que muestra.

La comprobación encuentra el atributo `ismap`. No prueba si los enlaces que lo sustituyen cubren todos los destinos que ofrecía el mapa antiguo, así que compárelos a mano.

## Ejemplos

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Regiones de venta" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Regiones de venta" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Región norte">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Región sur">
</map>
```
