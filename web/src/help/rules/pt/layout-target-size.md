---
title: Tornar os controlos suficientemente grandes, ou deixar espaço à sua volta
criteria: 2.5.8
---

## O que significa

Os controlos pequenos e próximos uns dos outros são fáceis de falhar e fáceis de premir por engano. Um controlo tem de ter pelo menos 24 por 24 píxeis CSS, ou espaço suficiente à sua volta: um círculo de 24 píxeis CSS centrado nele não pode tocar noutro controlo, nem no círculo de outro controlo pequeno.

A regra `target-size` do próprio motor de regras mede os controlos focáveis, como ligações e botões. Esta verificação mede os elementos clicáveis que o motor não avalia, como elementos com um tratamento de cliques ou um cursor de ponteiro que não são focáveis, e deixa-lhe todos os elementos que o motor avaliou, para que nenhum controlo seja contado duas vezes. Não reporta as ligações dentro de uma frase, cujo tamanho é definido pela linha de texto, nem os controlos com espaço suficiente à sua volta.

Reporta uma falha para um controlo pequeno que tenha uma função, um tratamento de cliques ou um índice de tabulação. Deixa para revisão um campo de formulário desenhado pelo próprio navegador (a exceção do agente de utilizador prevista no critério de sucesso), um campo com uma etiqueta que pode ser clicada em vez dele e um elemento que só se sabe ser clicável pelo cursor de ponteiro. As outras exceções, outro controlo na mesma página que faz o mesmo e é suficientemente grande, e um tamanho que é essencial, exigem a decisão de uma pessoa.

## Quem é afetado

- As pessoas com tremores ou destreza limitada.
- As pessoas que utilizam um ecrã tátil, um ponteiro de cabeça ou outros dispositivos apontadores.
- Qualquer pessoa que utilize um dispositivo em movimento.

## Como corrigir

1. Dê aos botões de ícone e a outros controlos pequenos pelo menos 24 por 24 píxeis CSS, por exemplo com `min-width`, `min-height` ou preenchimento (padding).
2. Deixe espaço entre os controlos pequenos, para que os seus círculos de 24 píxeis não se toquem.
3. Utilize elementos `button` e `a` reais em vez de elementos `div` ou `span` clicáveis; também funcionam com o teclado.
4. Faça com que a etiqueta de uma caixa de verificação ou de um botão de opção faça parte da área clicável, com um elemento `label`.

## Exemplos

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
