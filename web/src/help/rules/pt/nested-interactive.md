---
title: Não colocar um controlo dentro de outro controlo
criteria: 4.1.2
---

## O que significa

Um elemento interativo, como um botão, contém outro elemento que pode receber o foco do teclado, como uma ligação, um campo de formulário ou algo com `tabindex`. Algumas funções, incluindo `button`, `checkbox`, `tab`, `switch` e `img`, tratam o seu conteúdo como texto simples. As tecnologias de apoio leem-nas como uma só coisa, pelo que o controlo interior fica oculto para elas.

O resultado é uma paragem de foco que um leitor de ecrã anuncia sem nome ou com um nome confuso, ou um controlo a que não se consegue chegar nem utilizar. Um clique também pode acionar os dois controlos ao mesmo tempo, pelo que o resultado é difícil de prever.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que podem ouvir um controlo sem nome ou não ouvir de todo o controlo interior.
- Os utilizadores de teclado, que encontram paragens de tabulação a mais ou inesperadas.
- Os utilizadores de controlo por voz, que não conseguem designar o controlo interior pelo nome.
- As pessoas que utilizam manípulos, que têm de passar por cada paragem de foco.

## Como corrigir

1. Encontre o controlo exterior e o elemento focável no seu interior.
2. Retire o controlo interior para que os dois fiquem lado a lado, cada um com o seu nome.
3. Se toda a área tiver de funcionar como um só controlo, mantenha um controlo e transforme o elemento interior em conteúdo simples (por exemplo, substitua uma ligação aninhada por texto).
4. Se o elemento interior só precisar de ser clicável com o rato, remova o seu `tabindex` e trate o clique no controlo exterior.
5. Num cartão que é uma ligação mas também contém botões, faça apenas do cabeçalho uma ligação e deixe os outros controlos ao lado dele.

A verificação encontra o aninhamento no código. Uma pessoa continua a ter de decidir qual dos dois controlos o design realmente precisa.

## Exemplos

```html incorrect
<button type="button">
  Descarregar relatório
  <a href="/help/reports">O que é isto?</a>
</button>
```

```html correct
<button type="button">Descarregar relatório</button>
<a href="/help/reports">O que é isto?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Aceitar os <a href="/terms">termos</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Aceitar os termos</label>
<a href="/terms">Ler os termos</a>
```
