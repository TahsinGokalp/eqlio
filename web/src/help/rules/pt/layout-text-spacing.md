---
title: Manter o texto legível com um espaçamento maior
criteria: 1.4.12
---

## O que significa

Algumas pessoas leem com mais facilidade com mais espaço entre linhas, parágrafos, letras e palavras, e definem-no com uma extensão do navegador ou com a sua própria folha de estilos. A página não pode perder conteúdo quando o fazem: nenhum texto pode ficar cortado e nenhum texto se pode sobrepor a outro texto.

Durante a análise, um navegador real aplica a todos os elementos o espaçamento indicado pelo critério de sucesso: altura da linha de 1,5 vezes o tamanho da letra, espaço depois dos parágrafos de 2 vezes o tamanho da letra, espaçamento entre letras de 0,12 vezes e entre palavras de 0,16 vezes. A verificação compara o texto antes e depois. Reporta uma falha por cada caixa com o excesso oculto que passa a cortar texto que antes mostrava por completo, normalmente uma caixa com altura ou largura fixa.

O texto encurtado com reticências ou com um limite de linhas, e o texto que passa a sobrepor-se a outro texto, ficam para revisão: o texto completo pode estar disponível noutro sítio, ou a sobreposição pode ser intencional. A verificação olha para a página tal como é carregada; verifique manualmente os menus, as caixas de diálogo e as descrições (tooltips).

## Quem é afetado

- As pessoas com dislexia ou baixa visão que precisam de mais espaço para ler.
- As pessoas que utilizam as suas próprias folhas de estilos ou ferramentas de leitura.

## Como corrigir

1. Não dê às caixas que contêm texto uma `height` fixa; utilize `min-height` ou deixe-as crescer.
2. Evite `overflow: hidden` em caixas com texto, a menos que o texto seja mostrado por completo de outra forma.
3. Dimensione botões, separadores e etiquetas com preenchimento (padding) em vez de larguras e alturas fixas.
4. Deixe espaço para linhas mais longas na navegação e nos cartões, por exemplo permitindo que os itens passem para a linha seguinte.
5. Teste com um bookmarklet ou uma extensão de espaçamento do texto e verifique que todo o texto continua visível.

## Exemplos

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
