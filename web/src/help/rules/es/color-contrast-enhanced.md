---
title: Dar al texto un contraste más fuerte con su fondo
criteria: 1.4.6
---

## Qué significa

El color de este texto y el color que tiene detrás no se diferencian lo suficiente para el nivel AAA. El nivel AA pide una relación de contraste de al menos 4,5:1 para el texto normal y 3:1 para el texto grande; el nivel AAA pide al menos 7:1 para el texto normal y 4,5:1 para el texto grande. Texto grande significa 24 píxeles CSS o más, o unos 18,7 píxeles o más en negrita.

El texto que cumple AA pero no AAA es legible para muchas personas, pero más difícil de leer para las personas con menor sensibilidad al contraste, por ejemplo muchas personas con baja visión.

La comprobación automática calcula la relación a partir de los colores calculados. No siempre puede determinar el fondo: el texto sobre imágenes, degradados, capas semitransparentes o pseudoelementos puede señalarse como pendiente de revisión en lugar de como aprobado o fallo. Compruébelos a simple vista con un selector de color. Los controles desactivados, los logotipos y el texto puramente decorativo están exentos.

Este es un criterio de nivel AAA. WCAG no recomienda exigir el nivel AAA como política general para sitios enteros, y los resultados de esta regla no cambian la puntuación.

## A quién afecta

- Las personas con baja visión, que necesitan un contraste fuerte para distinguir las letras.
- Las personas con alteraciones de la visión del color, para quienes algunas parejas de colores se parecen más que para otras personas.
- Las personas mayores, cuya sensibilidad al contraste suele disminuir con la edad.
- Cualquier persona que lea con luz intensa o en una pantalla tenue o de baja calidad.

## Cómo corregirlo

1. Averigüe el color del texto y el color de fondo real que tiene detrás, incluida cualquier capa superpuesta.
2. Oscurezca el texto o aclare el fondo (o al revés en los temas oscuros) hasta que la relación llegue a 7:1, o a 4,5:1 para el texto grande.
3. Compruebe todos los estados: el paso del ratón, el foco, los enlaces visitados, los marcadores de posición y los mensajes de error también cuentan cuando contienen texto.
4. Para el texto sobre imágenes, añada un fondo sólido o semiopaco detrás del texto.
5. Actualice las variables de color de su sistema de diseño, para que la corrección se aplique en todas partes a la vez.

## Ejemplos

```html incorrect
<p style="color: #767676; background: #ffffff;">Devoluciones gratuitas en 30 días.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Devoluciones gratuitas en 30 días.</p>
```
