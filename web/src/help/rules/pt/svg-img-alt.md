---
title: Dar uma alternativa textual às imagens SVG
criteria: 1.1.1
---

## O que significa

Um elemento `<svg>` tem `role="img"` (ou uma função de imagem semelhante), mas não tem alternativa textual. Não tem um filho `<title>`, nem `aria-label`, nem `aria-labelledby`. A função indica às tecnologias de apoio que tratem o desenho como uma única imagem, pelo que um leitor de ecrã anuncia "imagem" sem nada que diga o que mostra.

O SVG em linha é utilizado em logótipos, ícones, gráficos e ilustrações. Se o desenho tiver significado, esse significado tem de estar disponível como texto.

## Quem é afetado

- As pessoas cegas e com baixa visão que utilizam um leitor de ecrã ou uma linha braille.
- Os utilizadores de controlo por voz, quando o SVG é o único conteúdo de uma ligação ou de um botão.
- As pessoas que utilizam ferramentas que leem o conteúdo da página em voz alta.

## Como corrigir

1. Adicione um `<title>` como primeiro filho do `<svg>` com uma descrição curta, ou adicione `aria-label` ao `<svg>`.
2. Se uma legenda visível já o descrever, aponte `aria-labelledby` para o `id` dessa legenda.
3. Num gráfico ou diagrama, mantenha o nome curto e dê os detalhes completos num texto próximo ou numa tabela.
4. Se o SVG for decorativo ou repetir um texto visível ao lado, remova `role="img"` e adicione antes `aria-hidden="true"`.
5. Dentro de uma ligação ou de um botão, o nome deve descrever a ação, como "Pesquisar", e não a forma, como "Lupa".

A verificação consegue saber se existe um nome. Não consegue saber se o nome corresponde à imagem; uma pessoa tem de o avaliar.

## Exemplos

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Aviso</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
