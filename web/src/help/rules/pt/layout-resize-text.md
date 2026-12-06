---
title: Manter o texto completo quando a página é ampliada para 200 %
criteria: 1.4.4
---

## O que significa

As pessoas com baixa visão ampliam as páginas para tornar o texto maior. Com uma ampliação de 200 %, todo o texto tem de continuar presente: nenhuma parte pode ficar cortada, escondida atrás de outro conteúdo ou sobreposta a outro texto.

Durante a análise, um navegador real dispõe a página como com uma ampliação de 200 %, com a área de visualização com metade da largura e metade da altura em píxeis CSS, como faz um navegador. A verificação compara o texto antes e depois. Reporta uma falha por cada caixa com o excesso oculto que passa a cortar texto que antes mostrava por completo, normalmente uma caixa com altura ou largura fixa que já não consegue conter o seu texto.

O texto encurtado com reticências ou com um limite de linhas, e o texto que passa a sobrepor-se a outro texto, ficam para revisão. Quando o primeiro tamanho de ecrã da análise tem menos de 640 píxeis de largura, a verificação não é executada: metade dele seria mais estreita do que os 320 píxeis que a verificação do reajuste do conteúdo já abrange. A verificação não testa a ampliação apenas do texto, que alguns navegadores oferecem; experimente-a manualmente.

## Quem é afetado

- As pessoas com baixa visão que ampliam a página para a ler.
- As pessoas mais velhas que preferem texto maior.
- As pessoas que leem em ecrãs pequenos ou distantes.

## Como corrigir

1. Utilize unidades relativas (`rem`, `em`, `%`) para os tamanhos de letra e para as caixas que contêm texto.
2. Não dê às caixas que contêm texto uma `height` ou `width` fixa com `overflow: hidden`.
3. Permita que a navegação e as barras de ferramentas passem para a linha seguinte ou se recolham num menu em larguras estreitas.
4. Não impeça a ampliação com `maximum-scale` ou `user-scalable=no` no elemento meta viewport.
5. Amplie a página para 200 % num navegador e verifique que todo o texto é mostrado por completo.

## Exemplos

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
