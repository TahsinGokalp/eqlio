---
title: Não deixar o elemento com foco ficar tapado por conteúdo fixo
criteria: 2.4.11
---

## O que significa

Quando um elemento recebe o foco do teclado, pelo menos parte dele tem de continuar visível. Cabeçalhos fixos, faixas de cookies, botões de chat e outros elementos fixos ou "sticky" ficam muitas vezes no ecrã enquanto a página se desloca, e podem tapar o elemento que acabou de receber o foco.

Durante a análise, um navegador real percorre a página com a tecla Tab. A verificação reporta uma falha quando o elemento com foco fica totalmente tapado por um elemento fixo ou "sticky" que tem fundo próprio. Reporta um elemento para revisão quando o elemento que o tapa não tem fundo, porque o elemento com foco pode continuar a ver-se através dele. Os elementos apenas parcialmente tapados não são reportados.

A verificação olha para a página tal como foi carregada. Faixas que aparecem mais tarde, ou menus que se abrem sobre o conteúdo, podem tapar o foco noutras situações, por isso percorra também a página com a tecla Tab.

## Quem é afetado

- Os utilizadores de teclado, que perdem a noção de onde estão quando o elemento com foco desaparece atrás de uma faixa.
- As pessoas com baixa visão que utilizam a ampliação, para quem os elementos fixos ocupam uma parte maior do ecrã.
- As pessoas com dificuldades de atenção ou de memória, que precisam de ver o que estão prestes a ativar.

## Como corrigir

1. Adicione `scroll-padding-top` ao contentor que se desloca (muitas vezes `html`) com a altura do cabeçalho fixo, para que os elementos com foco fiquem visíveis abaixo dele.
2. Utilize `scroll-margin` nos elementos que precisam de espaço adicional, por exemplo antes de um rodapé fixo.
3. Coloque as faixas de cookies e outras faixas de forma a não taparem o conteúdo, por exemplo no topo da página, no fluxo normal.
4. Permita fechar as faixas e as janelas de chat, e não as volte a abrir em cada página.
5. Percorra a página com a tecla Tab, também com uma ampliação elevada, e verifique que o elemento com foco está sempre visível.

## Exemplos

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
