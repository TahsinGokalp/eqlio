---
title: Dar um nome acessível a cada botão
criteria: 4.1.2
---

## O que significa

Um elemento `<button>`, ou um elemento com `role="button"`, não tem nome acessível. A tecnologia de apoio anuncia-o apenas como "botão", e as pessoas não conseguem saber o que faz antes de o premirem.

Isto é comum em botões com ícone: um "X" de fechar desenhado com um SVG, um ícone de menu de três linhas, ou um botão cujo único conteúdo é uma imagem sem texto `alt`. Também acontece quando a etiqueta existe mas está oculta com `aria-hidden="true"` ou `display: none`.

A verificação automática encontra botões sem qualquer nome. Não consegue avaliar se um nome tem significado; "Clicar", "Botão" ou "Ícone" passam na verificação, mas não dizem nada aos utilizadores. Leia os nomes pessoalmente.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem "botão" sem qualquer indicação da sua ação.
- Utilizadores de controlo por voz, que precisam de um nome para dizer para premir o botão.
- Pessoas que usam a lista de controlos do navegador para se deslocarem na página, onde os botões sem nome parecem todos iguais.

## Como corrigir

1. Coloque texto visível dentro do botão sempre que possível. Ajuda toda a gente, não só os utilizadores de tecnologia de apoio.
2. Num botão só com ícone, acrescente `aria-label` com a ação ("Fechar", "Abrir menu"), ou inclua texto visualmente oculto, e defina `aria-hidden="true"` no ícone decorativo.
3. Se o botão contiver um `<img>`, dê à imagem um `alt` que descreva a ação.
4. Em `<input type="button">` ou `<input type="submit">`, defina o atributo `value`.
5. Dê nome à ação, não ao ícone: "Pesquisar", não "Lupa".
6. Quando vários botões fazem coisas semelhantes, torne cada nome distinto, por exemplo "Remover caneca azul" em vez de cinco botões "Remover".

## Exemplos

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Fechar"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Pesquisar"></button>
```
