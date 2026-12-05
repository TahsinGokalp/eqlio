---
title: Hacer que los objetivos de clic y táctiles sean suficientemente grandes o estén bien espaciados
criteria: 2.5.8
---

## Qué significa

Un enlace, un botón u otro control mide menos de 24 por 24 píxeles CSS, y está tan cerca de otro control que no tiene suficiente espacio a su alrededor. Los objetivos pequeños y muy juntos son fáciles de fallar, y un desliz del dedo o del puntero activa el que no es.

Un objetivo pequeño es aceptable si tiene suficiente espacio: imagine un círculo de 24 píxeles de diámetro centrado en él; ese círculo no debe tocar otro objetivo ni el círculo de otro objetivo pequeño. También hay excepciones, por ejemplo los enlaces dentro de una frase de texto, los controles cuyo tamaño fija el navegador y no la página, y los casos en que otro control de la página hace lo mismo con un tamaño suficiente.

## A quién afecta

- Las personas con temblores, destreza limitada u otras discapacidades motrices.
- Las personas que usan pantallas táctiles, sobre todo con dedos más grandes o en movimiento.
- Las personas con baja visión que usan el zoom y manejan un puntero con menos precisión.
- Las personas mayores y cualquiera que use un dispositivo con un puntero menos preciso.

## Cómo corregirlo

1. Dé al control un tamaño de al menos 24 por 24 píxeles CSS, con `min-width`, `min-height` o relleno (padding); para las acciones principales, apunte a un tamaño mayor.
2. Si hace falta un icono visual pequeño, mantenga el icono pequeño pero agrande con relleno la zona clicable que lo rodea.
3. Si no, deje suficiente espacio entre los objetivos vecinos para que sus círculos de 24 píxeles no se solapen.
4. Compruebe si se aplica alguna excepción, como un enlace dentro del texto corrido; en ese caso, el objetivo puede quedarse como está.

La comprobación mide el tamaño y la separación de los objetivos tal como se dibujan. No siempre puede juzgar las excepciones, y los objetivos que se solapan con otro contenido pueden necesitar una revisión manual.

## Ejemplos

```html incorrect
<button type="button" aria-label="Anterior" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Siguiente" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Anterior" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Siguiente" style="min-width: 24px; min-height: 24px">›</button>
```
