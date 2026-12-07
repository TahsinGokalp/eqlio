---
title: Dar uma alternativa textual aos objetos incorporados
criteria: 1.1.1
---

## O que significa

Um elemento `<object>` não tem alternativa textual. Não tem `aria-label`, `aria-labelledby` nem `title`, nem conteúdo alternativo legível entre as suas etiquetas. Um leitor de ecrã só consegue dizer que há algo incorporado, não o que é.

O `<object>` é utilizado para incorporar coisas como PDF, imagens, ficheiros SVG ou conteúdo de plugins mais antigos. Seja o que for que mostre, as pessoas que não o conseguem ver, ou cujo navegador não o consegue apresentar, precisam de saber o que contém e de que outra forma lhe podem aceder.

## Quem é afetado

- As pessoas cegas e com baixa visão que utilizam um leitor de ecrã ou uma linha braille.
- As pessoas cujo navegador ou dispositivo não consegue apresentar o conteúdo incorporado.
- Os utilizadores de controlo por voz, que precisam de um nome para se referirem ao conteúdo.

## Como corrigir

1. Dê ao `<object>` um nome curto com `aria-label`, ou aponte `aria-labelledby` para um cabeçalho ou uma legenda visível.
2. Coloque conteúdo alternativo entre as etiquetas de abertura e de fecho, como uma frase que descreva o conteúdo e uma ligação para o descarregar. Os navegadores mostram-no quando não conseguem apresentar o objeto.
3. Num documento incorporado, crie também uma ligação direta para ele, para que as pessoas o possam abrir numa ferramenta que lhes convenha.
4. Se o objeto for puramente decorativo, dê-lhe `role="presentation"` ou `role="none"` para que seja ignorado; isto é raro.
5. Sempre que possível, utilize antes um elemento mais adequado: `<img>` com `alt` para imagens, `<video>` para vídeo.

A verificação consegue saber se existe um nome ou um texto alternativo. Uma pessoa tem de avaliar se descreve realmente o conteúdo.

## Exemplos

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Relatório anual de 2025">
  <p>O seu navegador não consegue mostrar este PDF.
    <a href="/reports/annual-2025.pdf">Descarregar o relatório anual de 2025 (PDF, 2 MB)</a>.</p>
</object>
```
