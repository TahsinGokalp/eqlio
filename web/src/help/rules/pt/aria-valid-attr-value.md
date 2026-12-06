---
title: Usar apenas valores permitidos nos atributos ARIA
criteria: 4.1.2
---

## O que significa

Um atributo ARIA deste elemento tem um valor que a especificação ARIA não permite. Cada atributo ARIA espera um determinado tipo de valor: `true` ou `false`, uma palavra de uma lista fixa, um número, ou o `id` de outro elemento. Quando o valor não se ajusta, os navegadores podem ignorar o atributo ou recorrer a um valor predefinido, e a tecnologia de apoio recebe informação errada ou em falta.

As causas típicas são um erro de escrita (`aria-expanded="ture"`), uma palavra da lista errada (`aria-live="on"`), ou uma referência a um `id` que não está na página (`aria-controls="menu-1"` quando o menu tem outro `id`).

A verificação automática consegue comparar um valor com o que a especificação permite e procurar os valores `id` referidos. Não consegue dizer se um valor válido corresponde ao que o controlo está realmente a fazer, como `aria-expanded="false"` num menu que está aberto; teste isso com tecnologia de apoio.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem ouvir o estado errado, como um menu recolhido comunicado como expandido, ou nenhum estado.
- Utilizadores de linhas braille e de outra tecnologia de apoio que lê as mesmas propriedades.
- Utilizadores de controlo por voz, quando uma referência quebrada elimina o nome que diriam.

## Como corrigir

1. Compare o atributo assinalado com os valores permitidos para ele. Os estados booleanos aceitam `true` ou `false`; os atributos de palavras-chave como `aria-live` aceitam apenas as palavras listadas (`off`, `polite`, `assertive`).
2. Corrija a ortografia e as maiúsculas. Os valores escrevem-se em minúsculas.
3. Nos atributos que apontam para outros elementos (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), assegure que cada `id` indicado existe na página. Separe vários valores `id` com espaços, não com vírgulas.
4. Se o valor for definido por um script, assegure que o script nunca escreve uma cadeia vazia, `undefined` ou `null`.
5. Remova por completo um atributo ARIA em vez de o deixar com um valor provisório.

## Exemplos

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 artigos no carrinho</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 artigos no carrinho</div>
```
