---
title: Dar um nome aos campos de entrada personalizados
criteria: 4.1.2
---

## O que significa

Um elemento com uma função de campo de entrada não tem nome acessível. As funções abrangidas são `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` e `textbox`. Trata-se de campos personalizados, normalmente construídos com elementos `<div>` e script, pelo que não podem usar um `<label for>` como os controlos de formulário nativos. O seu nome tem de vir de `aria-label`, de `aria-labelledby` ou de `title`.

Um campo sem nome é anunciado apenas pela sua função, por exemplo "editar texto" ou "controlo de deslize". O utilizador não consegue saber o que deve escrever ou escolher. O texto de marcador de posição (placeholder) ou um cabeçalho próximo não contam, a menos que estejam ligados ao campo no código.

A verificação encontra campos sem qualquer nome. Não consegue dizer se um nome é exato ou se corresponde à etiqueta visível, o que tem de ser revisto por uma pessoa.

## A quem afeta

- Utilizadores de leitores de ecrã, que chegam a um campo sem saber para que serve.
- Utilizadores de controlo por voz, que normalmente ativam um campo dizendo a sua etiqueta visível; isso só funciona se a etiqueta for também o nome do campo.
- Pessoas com deficiências cognitivas que usam ferramentas que leem as etiquetas em voz alta ou simplificam os formulários.

## Como corrigir

1. Considere usar antes um elemento nativo: `<input>`, `<select>` ou `<textarea>` com um `<label>` cobrem a maioria das necessidades e trazem consigo o suporte de teclado.
2. Se mantiver o campo personalizado, dê-lhe uma etiqueta visível e ligue-a com `aria-labelledby`, apontando para o `id` da etiqueta.
3. Se não houver espaço para uma etiqueta visível, use `aria-label`, mas assegure que a finalidade continua clara para quem vê, por exemplo através de um ícone e da sua descrição (tooltip).
4. Faça o nome corresponder ao texto da etiqueta visível, ou pelo menos começar por ele, para que os comandos de voz funcionem.
5. Não dependa apenas de `aria-placeholder` ou do texto de marcador de posição; é uma sugestão, não um nome.

## Exemplos

```html incorrect
<p>Notas de entrega</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Notas de entrega</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Volume"></div>
```
