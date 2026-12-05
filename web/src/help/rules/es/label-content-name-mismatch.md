---
title: Incluir la etiqueta visible en el nombre accesible del control
criteria: 2.5.3
---

## Qué significa

Un enlace, un botón u otro control muestra un texto en la pantalla, pero su nombre accesible no contiene ese texto. Esto suele ocurrir cuando un `aria-label` o `aria-labelledby` sustituye las palabras visibles por algo distinto. Por ejemplo, un botón dice "Enviar" en la pantalla pero tiene `aria-label="Remitir formulario"`.

Los usuarios del reconocimiento de voz activan los controles diciendo lo que ven: "hacer clic en Enviar". Si "Enviar" no forma parte del nombre, la orden falla o el programa tiene que recurrir a métodos más lentos, como superposiciones numeradas. Los usuarios de lectores de pantalla que pueden ver la pantalla también se confunden cuando oyen algo distinto de lo que se muestra.

La comprobación compara el texto visible con el nombre accesible y señala los casos en que el texto visible no está en el nombre. No siempre puede tratar iconos, abreviaturas o símbolos que se pronuncian de otra forma, así que los casos dudosos necesitan que una persona los valore.

## A quién afecta

- Las personas que controlan el equipo con la voz, a menudo por una discapacidad motriz o una lesión por esfuerzo repetitivo.
- Los usuarios de lectores de pantalla con algo de visión, que oyen una etiqueta y ven otra.
- Las personas con discapacidad cognitiva, para quienes las etiquetas que no coinciden añaden confusión.

## Cómo corregirlo

1. Haga que el nombre accesible empiece por el texto visible, palabra por palabra. "Enviar" puede convertirse en "Enviar mensaje", pero no en "Remitir".
2. Si hace falta contexto adicional, añádalo después de las palabras visibles, o póngalo en un texto oculto visualmente junto a ellas, en lugar de reemplazar el nombre entero.
3. Elimine `aria-label` cuando el texto visible por sí solo ya sea un buen nombre; el elemento toma entonces su nombre de su contenido.
4. Mantenga el mismo orden de las palabras y la misma ortografía. La puntuación y las mayúsculas importan poco, pero cambiar las palabras sí importa.
5. Trate por separado el texto que es solo un icono o un símbolo; la regla se aplica sobre todo a palabras reales mostradas en la pantalla.

## Ejemplos

```html incorrect
<button aria-label="Remitir formulario">Enviar</button>
<a href="/news" aria-label="Últimas novedades">Leer más noticias</a>
```

```html correct
<button>Enviar</button>
<a href="/news" aria-label="Leer más noticias sobre lanzamientos de productos">Leer más noticias</a>
```
