---
title: Dar uma etiqueta a cada campo de formulário
criteria: 4.1.2
---

## O que significa

Um campo de formulário, como um `<input>`, `<select>` ou `<textarea>`, não tem nome acessível. Nada diz às tecnologias de apoio para que serve o campo: não está associado a um elemento `<label>`, não tem `aria-label` nem `aria-labelledby`, e não tem `title`. Um leitor de ecrã diz então apenas "editar texto" ou "caixa de combinação", e o utilizador tem de adivinhar o que escrever.

O texto de marcação de posição (placeholder) não é um substituto fiável. Desaparece assim que o utilizador começa a escrever, tem muitas vezes pouco contraste e não é tratado como etiqueta de forma coerente pelos navegadores e pelas tecnologias de apoio.

A verificação consegue saber se um campo tem nome. Não consegue saber se o nome é claro ou se corresponde ao que o campo realmente pede; uma pessoa deve ler as etiquetas no contexto.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que não veem o texto próximo e dependem do nome do campo.
- Os utilizadores de controlo por voz, que dizem a etiqueta de um campo para se moverem até ele.
- As pessoas com incapacidades cognitivas ou de memória, que precisam que a etiqueta continue visível enquanto escrevem.
- As pessoas com incapacidades motoras, que beneficiam de um `<label>` clicável que torna o alvo maior.

## Como corrigir

1. Adicione um `<label>` visível a cada campo e associe-o com `for` e um `id` correspondente, ou coloque o campo dentro do `<label>`.
2. Faça com que o texto da etiqueta descreva o que deve ser introduzido: "Endereço de email", "Data de nascimento".
3. Se uma etiqueta visível realmente não couber no design, como um único campo de pesquisa ao lado de um botão "Pesquisar", utilize `aria-label` ou aponte `aria-labelledby` para um texto existente.
4. Não dependa apenas de `placeholder`. Pode mantê-lo para um valor de exemplo, mas acrescente também uma etiqueta real.
5. Num grupo de botões de opção ou de caixas de verificação, dê uma etiqueta a cada opção e coloque o grupo num `<fieldset>` com um `<legend>`.
6. Os campos ocultos (`type="hidden"`) não precisam de etiqueta.

## Exemplos

```html incorrect
<p>Email</p>
<input type="email" name="email" placeholder="nome@exemplo.pt">
```

```html correct
<label for="email">Email</label>
<input type="email" id="email" name="email" placeholder="nome@exemplo.pt">
```
