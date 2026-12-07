---
title: Dar texto visível a cada resumo de secção expansível
criteria: 4.1.2
---

## O que significa

Um elemento `<summary>`, o cabeçalho clicável de uma secção `<details>`, não tem texto que as tecnologias de apoio possam ler. Pode conter apenas um ícone, uma imagem sem alternativa textual, ou nada.

O `<summary>` funciona como um botão que abre e fecha a secção. Sem nome, um leitor de ecrã anuncia um controlo expansível, mas não consegue dizer o que abre, pelo que o utilizador tem de abrir todas as secções para saber o que contêm.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que ouvem um controlo sem nome.
- Os utilizadores de controlo por voz, que não têm nada para dizer para ativar o controlo.
- Os utilizadores que veem, quando tudo o que veem é um ícone sem explicação.

## Como corrigir

1. Coloque dentro do `<summary>` um texto curto e visível que diga o que a secção contém, como "Custos de envio".
2. Se o `<summary>` contiver uma imagem, dê à imagem uma alternativa textual, por exemplo um `alt` no `<img>`.
3. Se um ícone for apenas decoração ao lado do texto, oculte-o com `aria-hidden="true"`.
4. Apenas quando não for possível ter texto visível, adicione `aria-label` ao `<summary>`; o texto visível é mais claro para todos.
5. Certifique-se de que cada resumo da página é diferente, para que as pessoas consigam distinguir as secções.

A verificação consegue saber se o `<summary>` tem nome. Saber se esse nome descreve o conteúdo oculto cabe a uma pessoa.

## Exemplos

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>As encomendas acima de 50 euros têm envio gratuito.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Custos de envio</summary>
  <p>As encomendas acima de 50 euros têm envio gratuito.</p>
</details>
```
