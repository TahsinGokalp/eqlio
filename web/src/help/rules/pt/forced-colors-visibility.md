---
title: Manter visíveis os contornos dos controlos e os ícones com cores forçadas
criteria: 1.4.11
---

## O que significa

Com cores forçadas, como um tema de alto contraste no Windows, o navegador substitui as cores da página por um pequeno conjunto escolhido pela pessoa. As cores de fundo passam a ser a cor de fundo do tema, e os gradientes de fundo e as sombras de caixa são removidos. Um botão ou um campo cuja forma era mostrada apenas por um deles perde o contorno, e as pessoas deixam de ver onde está. Um ícone desenhado como uma forma colorida pode transformar-se num bloco liso de uma só cor, ou desaparecer.

Esta verificação só é executada quando o projeto ativa o modo de cores forçadas. Durante a análise, um navegador real ativa `forced-colors: active`. A verificação assinala os controlos, como botões, campos de formulário e elementos com `role="button"`, que não têm limite e cuja forma era mostrada apenas por uma cor de fundo, um gradiente ou uma sombra de caixa. Assinala também imagens pequenas sem texto, como ícones SVG, de máscara CSS e de fundo com até 96 píxeis, que ficam reduzidas a uma única cor lisa. Um caso típico é um ícone desenhado com `mask-image` e `background-color`.

Todos os resultados ficam para revisão: a verificação vê que o contorno ou a imagem mudou, não se as pessoas ainda conseguem usar o controlo. No mesmo modo, a análise compara também cada elemento focável com e sem foco, e assinala o foco que deixou de ser visível na regra de teclado `keyboard-focus-visible`, também para revisão.

## A quem afeta

- Pessoas com baixa visão que usam um tema de alto contraste para ler o ecrã.
- Pessoas com sensibilidade à luz ou enxaqueca que usam cores forçadas escuras.
- Pessoas com dificuldades de leitura que escolhem as suas próprias cores para reduzir o esforço visual.

## Como corrigir

1. Dê aos botões e aos campos um limite transparente, como `border: 1px solid transparent`. As cores forçadas tornam-no visível.
2. Desenhe os ícones SVG com `currentColor`, para que assumam a cor de texto escolhida pela pessoa.
3. Nos ícones desenhados com uma máscara CSS, defina `background-color: CanvasText` ou `ButtonText` dentro de `@media (forced-colors: active)`, ou use `forced-color-adjust` com cuidado.
4. Não dependa de `box-shadow` para o foco nem para o contorno de um controlo; use `outline`, que as cores forçadas mantêm.
5. Ative pessoalmente um tema de alto contraste e verifique que todos os controlos e ícones continuam visíveis.

## Exemplos

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
