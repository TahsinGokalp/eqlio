---
title: Permitir que os utilizadores alterem o espaçamento de texto definido em estilos em linha
criteria: 1.4.12
---

## O que significa

Um elemento define `line-height`, `letter-spacing` ou `word-spacing` no seu atributo `style` e marca-o com `!important`. Os estilos em linha marcados como importantes prevalecem sobre quase todas as folhas de estilo do utilizador, extensões do navegador ou ferramentas de leitura, pelo que as pessoas que precisam de um espaçamento maior para ler com conforto não o conseguem alterar neste texto.

A WCAG espera que as pessoas possam aumentar a altura da linha para 1,5 vezes o tamanho da letra, o espaçamento entre parágrafos para 2 vezes, o espaçamento entre letras para 0,12 vezes e o espaçamento entre palavras para 0,16 vezes, sem perda de conteúdo ou de funcionalidade. Isso só é possível se a página não fixar estes valores.

A verificação automática analisa apenas os atributos `style` em linha. Não vê as regras `!important` das folhas de estilo, e não testa se o texto se sobrepõe ou fica cortado quando o espaçamento aumenta. Experimente um marcador (bookmarklet) de espaçamento de texto ou uma folha de estilo do utilizador para verificar a página inteira.

## A quem afeta

- Pessoas com dislexia, que muitas vezes leem com mais facilidade com mais espaço entre letras, palavras e linhas.
- Pessoas com baixa visão, que podem combinar um espaçamento maior com a ampliação.
- Pessoas com deficiências cognitivas, que beneficiam de um texto menos apertado.

## Como corrigir

1. Remova `!important` das declarações `line-height`, `letter-spacing` e `word-spacing` em linha.
2. Melhor ainda, passe o espaçamento para a folha de estilo, onde é mais fácil de gerir e de alterar.
3. Evite alturas fixas nos contentores com texto, para que as linhas possam mudar de linha e a caixa possa crescer quando o espaçamento aumenta.
4. Evite `overflow: hidden` nas caixas de texto, a menos que tenha a certeza de que o conteúdo continua a caber com um espaçamento maior.
5. Teste com os valores de espaçamento acima aplicados e verifique que nenhum texto fica cortado, sobreposto ou oculto.

## Exemplos

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  A entrega demora três a cinco dias úteis.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  A entrega demora três a cinco dias úteis.
</p>
```
