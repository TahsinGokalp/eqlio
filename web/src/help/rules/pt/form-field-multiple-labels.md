---
title: Usar um único elemento label por campo de formulário
criteria: 3.3.2
---

## O que significa

Um campo de formulário está ligado a mais do que um elemento `<label>`, seja através de vários elementos `<label for>` com o mesmo destino, seja através de uma combinação de um `<label>` envolvente com um `<label for>`. Os navegadores e as tecnologias de apoio tratam isto de forma inconsistente: alguns leem todas as etiquetas, outros só a primeira, e outros só a última. Os utilizadores podem ouvir um nome incompleto ou confuso para o campo.

Isto acontece muitas vezes quando uma sugestão ou uma mensagem de erro é marcada como um segundo `<label>`, ou quando um design repete a etiqueta para ecrãs pequenos.

A verificação automática conta as etiquetas que apontam para um campo. Não consegue dizer qual delas contém o nome real, nem se o texto adicional é uma sugestão que deveria estar noutro sítio; isso tem de ser decidido a partir do conteúdo.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem ouvir apenas parte da etiqueta, ou ouvir uma sugestão quando esperam o nome do campo.
- Utilizadores de controlo por voz, que podem não saber que texto da etiqueta dizer para chegar ao campo.
- Pessoas com deficiências cognitivas, que beneficiam de uma etiqueta clara e coerente por campo.

## Como corrigir

1. Mantenha um `<label>` por campo, com o nome do campo.
2. Transforme o texto de sugestão, os exemplos de formato e as mensagens de erro em elementos normais, como um `<span>` ou um `<p>`, e ligue-os com `aria-describedby` no campo.
3. Se uma etiqueta tiver mesmo de combinar vários textos visíveis, use `aria-labelledby` com uma lista de valores `id` em vez de elementos `<label>` adicionais.
4. Não combine um `<label>` envolvente com um `<label for>` separado para o mesmo campo.
5. Se existir uma etiqueta duplicada para outro tamanho de ecrã, mostre ou oculte um único elemento com CSS em vez de ter dois.

## Exemplos

```html incorrect
<label for="dob">Data de nascimento</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Use o formato DD/MM/AAAA</label>
```

```html correct
<label for="dob">Data de nascimento</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Use o formato DD/MM/AAAA</p>
```
