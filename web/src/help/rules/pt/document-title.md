---
title: Dar um título a cada página
criteria: 2.4.2
---

## O que significa

A página não tem um elemento `<title>` no seu `<head>`, ou o título está vazio. O título é a primeira coisa que um leitor de ecrã anuncia quando uma página carrega, e é o texto mostrado nos separadores do navegador, no histórico, nos marcadores e nos resultados de pesquisa.

Sem ele, as pessoas não conseguem saber em que página estão nem distinguir os separadores abertos. Os navegadores recorrem ao endereço, o que raramente ajuda.

A verificação automática confirma que existe um título não vazio. Não consegue dizer se o título descreve a página. Um título como "Sem título", "Início" em todas as páginas, ou o mesmo nome do sítio em todo o lado passa na verificação, mas continua a deixar os utilizadores a adivinhar. Nas aplicações de página única, verifique também se o título muda quando a vista muda.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem primeiro o título e o usam para confirmar onde estão.
- Pessoas com deficiências cognitivas ou de memória, que dependem de títulos claros para não se perderem entre separadores e páginas.
- Pessoas com muitos separadores abertos, incluindo utilizadores de teclado e de ampliadores, que alternam entre eles pelo título.

## Como corrigir

1. Acrescente um elemento `<title>` dentro do `<head>` em cada página.
2. Descreva primeiro o conteúdo próprio da página e depois o nome do sítio: "Histórico de encomendas – Padaria Northwind".
3. Torne cada título único dentro do sítio, para que as páginas se possam distinguir no histórico e nos marcadores.
4. Inclua o estado importante quando ajudar, como "Erro: Finalizar compra" depois de um envio falhado, ou o número do passo num formulário com vários passos.
5. Numa aplicação de página única, atualize `document.title` sempre que a vista mudar.
6. Mantenha os títulos concisos; os separadores e os resultados de pesquisa cortam os títulos longos.

## Exemplos

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Histórico de encomendas – Padaria Northwind</title>
</head>
```
