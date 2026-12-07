---
title: Disponibilizar uma forma de ignorar o conteúdo repetido
criteria: 2.4.1
---

## O que significa

A página não oferece forma de saltar os blocos que se repetem em todas as páginas, como o cabeçalho do sítio e a navegação principal. A verificação procura pelo menos um dos seguintes: um marco (landmark) `<main>` (ou `role="main"`), uma ligação para saltar para o conteúdo que aponte para o conteúdo principal, ou cabeçalhos que assinalem onde começam as secções. Não encontrou nenhum.

Sem estes mecanismos, um utilizador de teclado tem de percorrer com a tecla Tab todos os itens de menu em todas as páginas antes de chegar ao conteúdo, e um utilizador de leitor de ecrã não tem forma rápida de saltar para onde a página realmente começa.

A verificação automática só consegue confirmar que um destes mecanismos existe. Não consegue dizer se uma ligação para saltar para o conteúdo funciona de facto, se o elemento `<main>` envolve o conteúdo certo, nem se os cabeçalhos estão bem colocados. Teste-os manualmente.

## A quem afeta

- Utilizadores de teclado, que podem precisar de dezenas de toques de tecla para passar a navegação em cada página.
- Utilizadores de leitores de ecrã, que dependem dos marcos e dos cabeçalhos para se deslocarem na página.
- Pessoas com deficiências motoras que usam manípulos ou outros métodos de entrada lentos, para quem cada passo adicional custa.

## Como corrigir

1. Envolva o conteúdo principal de cada página num único elemento `<main>`.
2. Use `<header>`, `<nav>` e `<footer>` para as outras regiões, para que a tecnologia de apoio as possa listar como marcos.
3. Acrescente uma ligação "Saltar para o conteúdo principal" como primeiro elemento focável. Pode ficar oculta até receber o foco, mas tem de ficar visível nesse momento.
4. Faça a ligação apontar para o `id` do conteúdo principal e verifique que o foco se desloca realmente para lá quando é usada.
5. Dê um cabeçalho ao conteúdo principal, normalmente um `<h1>`, para que a navegação por cabeçalhos também funcione.

## Exemplos

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Histórico de encomendas</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Saltar para o conteúdo principal</a>
  <header><nav aria-label="Principal">...</nav></header>
  <main id="main"><h1>Histórico de encomendas</h1>...</main>
</body>
```
