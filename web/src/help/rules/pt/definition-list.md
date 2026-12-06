---
title: Limitar as listas de descrições a termos e descrições
criteria: 1.3.1
---

## O que significa

Um elemento `<dl>` contém algo diferente do que uma lista de descrições pode conter. Um `<dl>` é uma lista de grupos de nome e valor: cada grupo tem um ou mais termos `<dt>` seguidos de uma ou mais descrições `<dd>`. Diretamente dentro de um `<dl>` só pode haver elementos `<dt>` e `<dd>`, elementos `<div>` que envolvam cada um um grupo completo, e `<script>` ou `<template>`.

Quando um `<p>`, um `<span>`, um cabeçalho ou texto solto está diretamente na lista, ou um `<dd>` aparece antes de qualquer `<dt>`, a estrutura fica quebrada. A tecnologia de apoio pode comunicar o número errado de itens, saltar conteúdo ou não associar os termos às suas descrições.

A verificação automática analisa a estrutura do código. Não consegue dizer se uma lista de descrições é, à partida, a escolha certa; uma pessoa tem de decidir se o conteúdo é realmente um conjunto de termos e valores.

## A quem afeta

- Utilizadores de leitores de ecrã, que dependem da estrutura da lista para saber quantos itens existem e que descrição pertence a que termo.
- Utilizadores de linhas braille, que recebem a mesma estrutura de outra forma.
- Pessoas que usam ferramentas de leitura ou de reformatação que dependem de código correto.

## Como corrigir

1. Assegure que cada filho do `<dl>` é um `<dt>`, um `<dd>`, um `<div>`, um `<script>` ou um `<template>`.
2. Ordene cada grupo: primeiro o termo ou termos `<dt>`, depois a descrição ou descrições `<dd>`.
3. Mova os cabeçalhos, parágrafos e outros conteúdos para fora do `<dl>`, ou para dentro de um `<dd>`.
4. Se precisar de um contentor para estilos, use um `<div>` à volta de exatamente um grupo, e coloque nele apenas elementos `<dt>` e `<dd>`.
5. Se o conteúdo não for um conjunto de termos e valores, use antes uma lista simples ou parágrafos.

## Exemplos

```html incorrect
<dl>
  <h3>Envio</h3>
  <dd>2 a 4 dias úteis</dd>
  <dt>Prazo de entrega</dt>
  <span>Devoluções: 30 dias</span>
</dl>
```

```html correct
<h3>Envio</h3>
<dl>
  <dt>Prazo de entrega</dt>
  <dd>2 a 4 dias úteis</dd>
  <div><dt>Devoluções</dt><dd>30 dias</dd></div>
</dl>
```
