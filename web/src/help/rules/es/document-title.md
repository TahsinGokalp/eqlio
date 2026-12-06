---
title: Dar un título a cada página
criteria: 2.4.2
---

## Qué significa

La página no tiene ningún elemento `<title>` en su `<head>`, o el título está vacío. El título es lo primero que anuncia un lector de pantalla cuando se carga una página, y es el texto que se muestra en las pestañas del navegador, en el historial, en los marcadores y en los resultados de búsqueda.

Sin él, las personas no pueden saber a qué página han llegado ni distinguir las pestañas abiertas. Los navegadores muestran en su lugar la dirección, que rara vez es útil.

La comprobación automática confirma que existe un título no vacío. No puede saber si el título describe la página. Un título como "Sin título", "Inicio" en todas las páginas o el mismo nombre del sitio en todas partes pasa la comprobación pero sigue dejando a los usuarios adivinando. En las aplicaciones de una sola página, compruebe también que el título cambia cuando cambia la vista.

## A quién afecta

- Los usuarios de lector de pantalla, que oyen primero el título y lo usan para confirmar dónde están.
- Las personas con discapacidad cognitiva o de memoria, que dependen de títulos claros para no perder la pista de las pestañas y las páginas.
- Las personas con muchas pestañas abiertas, incluidos los usuarios de teclado y de magnificador, que cambian de una a otra por su título.

## Cómo corregirlo

1. Añada un elemento `<title>` dentro de `<head>` en cada página.
2. Describa primero el contenido propio de la página y después el nombre del sitio: "Historial de pedidos – Panadería Northwind".
3. Haga que cada título sea único dentro del sitio, para que las páginas se puedan distinguir en el historial y en los marcadores.
4. Incluya el estado importante cuando ayude, como "Error: Pago" después de un envío fallido, o el número de paso en un formulario de varios pasos.
5. En una aplicación de una sola página, actualice `document.title` cada vez que cambie la vista.
6. Mantenga los títulos concisos; las pestañas y los resultados de búsqueda recortan los títulos largos.

## Ejemplos

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Historial de pedidos – Panadería Northwind</title>
</head>
```
