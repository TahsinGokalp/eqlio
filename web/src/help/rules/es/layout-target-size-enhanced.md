---
title: Hacer que los controles midan al menos 44 por 44 píxeles CSS
criteria: 2.5.5
---

## Qué significa

El nivel AAA pide objetivos de clic y de toque de al menos 44 por 44 píxeles CSS. A diferencia del criterio de nivel AA (24 por 24 píxeles), no tiene excepción por espaciado: un control pequeño se señala aunque tenga espacio a su alrededor.

La comprobación mide cada elemento de la página en el que se puede hacer clic, tal como se cargó: enlaces, botones, campos de formulario, elementos con un rol de control, un controlador de clic o un `tabindex`, y elementos que definen un cursor de puntero. No señala los enlaces dentro de una frase, cuyo tamaño fija la línea de texto. Deja para revisión un campo de formulario que dibuja el propio navegador, un campo con una etiqueta en la que se puede hacer clic en su lugar, y un elemento que solo se reconoce como clicable por su cursor de puntero. Si otro control de la página hace lo mismo con un tamaño suficiente, o si un tamaño es esencial, necesita que una persona lo decida.

Este es un criterio de nivel AAA. WCAG no recomienda exigir el nivel AAA como política general para sitios enteros, y los resultados de esta regla no cambian la puntuación.

## A quién afecta

- Las personas con temblores, con destreza limitada o con otra discapacidad motriz.
- Las personas que usan una pantalla táctil, un puntero de cabeza u otros dispositivos señaladores.
- Las personas con baja visión que usan el zoom y manejan un puntero con menos precisión.
- Cualquier persona que use un dispositivo en movimiento.

## Cómo corregirlo

1. Haga que el control mida al menos 44 por 44 píxeles CSS, con `min-width`, `min-height` o relleno (padding).
2. Si hace falta un icono pequeño, mantenga el icono pequeño pero amplíe la zona clicable a su alrededor con relleno.
3. Si un control pequeño no puede crecer, ofrezca en la misma página otro control que haga lo mismo y sea suficientemente grande.

## Ejemplos

```html incorrect
<button type="button" aria-label="Cerrar" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Cerrar" style="min-width: 44px; min-height: 44px">×</button>
```
