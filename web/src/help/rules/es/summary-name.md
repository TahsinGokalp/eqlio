---
title: Dar un texto visible al resumen de cada sección desplegable
criteria: 4.1.2
---

## Qué significa

Un elemento `<summary>`, el encabezado en el que se hace clic de una sección `<details>`, no tiene ningún texto que la tecnología de apoyo pueda leer. Puede contener solo un icono, una imagen sin alternativa textual, o nada en absoluto.

El `<summary>` funciona como un botón que abre y cierra la sección. Sin un nombre, un lector de pantalla anuncia un control desplegable pero no puede decir qué abre, así que el usuario tiene que abrir cada sección para saber qué contiene.

## A quién afecta

- Los usuarios de lectores de pantalla, que oyen un control sin nombre.
- Los usuarios del control por voz, que no tienen nada que decir para activar el control.
- Los usuarios que ven la pantalla, cuando lo único que ven es un icono sin explicación.

## Cómo corregirlo

1. Ponga dentro del `<summary>` un texto breve y visible que diga lo que contiene la sección, como "Gastos de envío".
2. Si el `<summary>` contiene una imagen, dé a la imagen una alternativa textual, por ejemplo un `alt` en el `<img>`.
3. Si un icono es solo decoración junto al texto, ocúltelo con `aria-hidden="true"`.
4. Solo cuando no sea posible un texto visible, añada `aria-label` al `<summary>`; un texto visible es más claro para todos.
5. Asegúrese de que cada resumen de la página sea distinto, para que las personas puedan diferenciar las secciones.

La comprobación puede saber si el `<summary>` tiene nombre. Si ese nombre describe el contenido oculto lo tiene que decidir una persona.

## Ejemplos

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Los pedidos de más de 50 euros tienen envío gratuito.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Gastos de envío</summary>
  <p>Los pedidos de más de 50 euros tienen envío gratuito.</p>
</details>
```
