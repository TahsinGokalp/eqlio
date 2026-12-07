---
title: Usar apenas valores de função ARIA válidos
criteria: 4.1.2
---

## O que significa

Um elemento tem um atributo `role` cujo valor não é uma função ARIA real e utilizável. Pode ser um erro de escrita (`navgation`), um valor inventado (`nav`, `card`, `tooltip-trigger`) ou uma função abstrata. As funções abstratas como `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` e `composite` existem apenas para organizar a especificação; os autores não as devem colocar em elementos.

Os navegadores ignoram os valores de função que não reconhecem. Se nenhum dos valores do atributo for válido, o elemento volta à sua função nativa, ou, num `<div>` ou `<span>`, a nenhuma função com significado. O autor provavelmente queria um marco (landmark), um widget ou outra estrutura, e os utilizadores de tecnologia de apoio nunca o recebem.

A verificação confirma que cada valor de função é uma função válida e não abstrata. Não consegue dizer se a função escolhida é a adequada para o elemento, o que continua a exigir critério.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem os marcos para navegar ou ouvem controlos sem a função pretendida.
- Utilizadores de linhas braille, que recebem a mesma informação em falta.
- Utilizadores de controlo por voz, cujos comandos dependem de saber que tipo de controlo é um elemento.

## Como corrigir

1. Verifique a ortografia com a lista de funções da especificação ARIA. Os valores de função escrevem-se em minúsculas.
2. Substitua os valores inventados ou abstratos pela função concreta de que precisa, como `navigation`, `button` ou `tabpanel`.
3. Melhor ainda, use o elemento nativo que já tem essa função: `<nav>`, `<button>`, `<main>`, `<header>`, entre outros.
4. Se o valor servia apenas de gancho para estilos ou scripts, passe-o para uma classe ou um atributo de dados.
5. Se indicar várias funções como alternativas, assegure que pelo menos a primeira é válida e amplamente suportada.

## Exemplos

```html incorrect
<div role="nav">
  <a href="/">Início</a>
  <a href="/blog">Blogue</a>
</div>
<div role="input" contenteditable="true" aria-label="Comentário"></div>
```

```html correct
<nav>
  <a href="/">Início</a>
  <a href="/blog">Blogue</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Comentário"></div>
```
