---
title: Não usar atributos ARIA proibidos para o elemento
criteria: 4.1.2
---

## O que significa

Um elemento usa um atributo ARIA que é explicitamente proibido para a sua função. O caso mais comum é um nome, `aria-label` ou `aria-labelledby`, num elemento que não pode ter nome. Isso inclui os elementos `<div>` e `<span>` simples sem função (a sua função é `generic`), os elementos com `role="presentation"` ou `role="none"` e as funções de nível de texto como `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` e `caption`.

Os navegadores e os leitores de ecrã tratam estes atributos de forma inconsistente. Alguns ignoram a etiqueta e o texto nunca chega ao utilizador; outros leem-na em vez do conteúdo, e o texto visível perde-se. Em qualquer dos casos, o autor não pode confiar no que é ouvido.

A verificação encontra o atributo proibido. Não consegue saber o que o autor pretendia com ele, por isso é preciso decidir como exprimir essa informação corretamente.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem perder a etiqueta ou o conteúdo que ela substituiu, consoante o software que usam.
- Utilizadores de linhas braille, que enfrentam a mesma inconsistência.
- Utilizadores de controlo por voz, que não podem contar com a etiqueta para indicar o elemento.

## Como corrigir

1. Pergunte-se para que servia a etiqueta. Se acrescenta informação que quem vê obtém de um ícone ou símbolo, coloque essa informação em texto visível ou em texto visualmente oculto dentro do elemento.
2. Se o elemento for na realidade uma imagem feita de texto ou símbolos, como uma classificação por estrelas, dê-lhe `role="img"` e mantenha o `aria-label`.
3. Se o elemento for na realidade interativo, use um controlo adequado como `<button>`, que pode ter nome.
4. Se a etiqueta repetir texto visível, basta removê-la.
5. Para `role="none"` ou `role="presentation"`, remova a função ou o atributo; um elemento não pode estar ao mesmo tempo excluído da semântica e ter nome.

## Exemplos

```html incorrect
<span aria-label="Classificação: 4 em 5">★★★★☆</span>
<p aria-label="Importante">O pagamento vence no primeiro dia do mês.</p>
```

```html correct
<span role="img" aria-label="Classificação: 4 em 5">★★★★☆</span>
<p><strong>Importante:</strong> O pagamento vence no primeiro dia do mês.</p>
```
