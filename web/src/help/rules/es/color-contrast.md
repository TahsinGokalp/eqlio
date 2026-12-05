---
title: Hacer que el texto destaque claramente sobre su fondo
criteria: 1.4.3
---

## Qué significa

El color de este texto y el color que tiene detrás son demasiado parecidos. WCAG mide la diferencia como una relación de contraste, de 1:1 (ninguna diferencia) a 21:1 (negro sobre blanco). El texto normal necesita al menos 4,5:1. El texto grande necesita al menos 3:1; grande significa 24 píxeles CSS o más, o unos 18,7 píxeles o más en negrita.

El texto por debajo de estas relaciones es difícil o imposible de leer para muchas personas, sobre todo en un teléfono a pleno sol o en una pantalla de mala calidad.

La comprobación automática calcula la relación a partir de los colores calculados. No siempre puede determinar el fondo: el texto sobre imágenes, degradados, capas semitransparentes o pseudoelementos puede señalarse como pendiente de revisión en lugar de como un resultado claro de aprobado o fallo. Compruébelos a simple vista con un selector de color. Los controles desactivados, los logotipos y el texto puramente decorativo están exentos.

## A quién afecta

- Las personas con baja visión, que necesitan un contraste fuerte para distinguir las letras.
- Las personas con alteraciones de la visión del color, para quienes algunas parejas de colores se parecen mucho más que para otras personas.
- Las personas mayores, cuya sensibilidad al contraste suele disminuir con la edad.
- Cualquier persona que lea con luz intensa o en una pantalla tenue o de baja calidad.

## Cómo corregirlo

1. Averigüe el color del texto y el color de fondo real que tiene detrás, incluida cualquier capa superpuesta.
2. Oscurezca el texto o aclare el fondo (o al revés en los temas oscuros) hasta que la relación llegue a 4,5:1, o a 3:1 para el texto grande.
3. Compruebe todos los estados: el paso del ratón, el foco, los enlaces visitados, los marcadores de posición y los mensajes de error cuentan todos cuando contienen texto.
4. Para el texto sobre imágenes, añada un fondo sólido o semiopaco detrás del texto, en lugar de confiar en una parte de la foto que resulta ser oscura.
5. Actualice los tokens de color de su sistema de diseño, para que la corrección se aplique en todas partes a la vez.
6. Apunte un poco por encima del mínimo; el redondeo y el suavizado pueden hacer que las fuentes finas parezcan más claras de lo que indican los números.

## Ejemplos

```html incorrect
<p style="color: #999999; background: #ffffff;">Devoluciones gratuitas en 30 días.</p>
<button style="color: #ffffff; background: #7fb2f0;">Continuar</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Devoluciones gratuitas en 30 días.</p>
<button style="color: #ffffff; background: #1f5fae;">Continuar</button>
```
