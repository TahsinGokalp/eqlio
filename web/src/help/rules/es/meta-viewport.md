---
title: Permitir ampliar la página con el zoom
criteria: 1.4.4
---

## Qué significa

El elemento `<meta name="viewport">` de la página impide que las personas amplíen con el zoom. O bien establece `user-scalable=no` (o `0`), o bien establece un `maximum-scale` tan bajo que la página no se puede ampliar al doble de su tamaño.

En teléfonos y tabletas, el zoom con dos dedos suele ser la única forma de hacer legible un texto pequeño. Cuando una página lo desactiva, las personas que necesitan un texto más grande no tienen forma de conseguirlo. Algunos navegadores móviles ya ignoran estos ajustes, pero muchas aplicaciones y navegadores integrados todavía los respetan, así que la página no debe contar con ello.

## A quién afecta

- Las personas con baja visión que amplían el texto para leerlo.
- Las personas mayores y cualquiera que lea en una pantalla pequeña con poca luz.
- Las personas con discapacidad cognitiva o de lectura, a quienes un texto más grande les resulta más fácil de seguir.
- Las personas que amplían para ver pequeños detalles en imágenes, mapas o gráficos.

## Cómo corregirlo

1. Elimine `user-scalable=no` o `user-scalable=0` del atributo `content`.
2. Elimine `maximum-scale`, o asígnele al menos `2` (un valor de `5` o más es mejor, para que se pueda ampliar mucho más allá del doble).
3. Mantenga `width=device-width, initial-scale=1`, que es lo que necesitan la mayoría de las páginas adaptables.
4. Compruebe que el diseño sigue funcionando con zoom: el texto debe reajustarse y no quedar cortado ni solaparse.
5. Si se desactivó el zoom para evitar que el diseño salte, por ejemplo cuando un campo de formulario recibe el foco, corrija en su lugar la causa, por ejemplo dando a los campos de formulario un tamaño de letra de al menos 16px.

La comprobación solo lee los ajustes de viewport. No puede saber si la página sigue funcionando bien con un zoom del 200%, así que pruébelo usted mismo.

## Ejemplos

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
