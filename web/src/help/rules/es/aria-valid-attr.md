---
title: Usar solo nombres de atributos ARIA reales
criteria: 4.1.2
---

## Qué significa

Un elemento tiene un atributo que empieza por `aria-` pero que no está definido en la especificación ARIA. Los navegadores solo transmiten los atributos que conocen, así que uno mal escrito o inventado se ignora sin avisar. El estado o la relación que debía describir nunca llega a la tecnología de apoyo.

La mayoría de los casos son erratas (`aria-lable`, `aria-labeledby` con una sola "l"), nombres inventados copiados de un proyecto a otro o atributos de un borrador antiguo de la especificación. A veces una biblioteca de componentes usa el prefijo `aria-` para sus propios ajustes, con el mismo efecto.

La comprobación automática compara el nombre de cada atributo `aria-` con la lista de la especificación. No puede saber qué quería escribir usted, así que tendrá que decidir qué atributo real debe sustituirlo, si es que alguno debe hacerlo.

## A quién afecta

- Los usuarios de lector de pantalla, que se pierden el nombre, el estado o la descripción que debía aportar el atributo.
- Los usuarios de control por voz, cuando el atributo erróneo debía dar nombre a un control.
- Los desarrolladores que mantienen la página, que pueden creer que el elemento es accesible porque tiene un atributo ARIA.

## Cómo corregirlo

1. Revise cada atributo señalado y busque el nombre correcto. Las correcciones habituales son `aria-label`, `aria-labelledby` (con dos "l"), `aria-describedby` y `aria-expanded`.
2. Si el atributo no está pensado para la tecnología de apoyo, cámbielo por un atributo `data-`, por ejemplo `data-tooltip-position`.
3. Si ningún atributo real se ajusta a lo que necesita, busque un elemento HTML nativo o un rol ARIA distinto en lugar de inventar uno.
4. Después de cambiar el nombre, compruebe que el valor es válido para el atributo corregido y que el atributo está permitido en el rol del elemento.
5. Preste atención al problema en las plantillas y los componentes compartidos, donde una sola errata puede repetirse en muchas páginas.

## Ejemplos

```html incorrect
<input type="search" aria-lable="Buscar productos">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Cerrar cuadro de diálogo</span>
```

```html correct
<input type="search" aria-label="Buscar productos">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Cerrar cuadro de diálogo</span>
```
