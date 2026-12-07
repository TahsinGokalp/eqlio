---
title: Usar valores autocomplete válidos nos campos de dados pessoais
criteria: 1.3.5
---

## O que significa

Um campo de formulário tem um atributo `autocomplete` cujo valor o navegador não reconhece, ou o valor não é adequado ao tipo de campo. O HTML define um conjunto fixo de palavras-chave como `name`, `email`, `tel`, `street-address` e `postal-code`. Quando um campo usa uma delas corretamente, os navegadores podem preenchê-lo com dados guardados, e as ferramentas de apoio podem acrescentar-lhe ícones ou etiquetas conhecidos.

Um valor inventado (`autocomplete="mail"`), um erro de escrita, palavras-chave pela ordem errada, ou uma palavra-chave incompatível com o tipo de campo (como `autocomplete="email"` numa caixa de verificação) faz com que nada disto funcione.

A verificação automática consegue confirmar que um valor é válido e adequado ao tipo de campo. Não consegue dizer se falta por completo `autocomplete` num campo que recolhe dados pessoais, nem se a palavra-chave descreve aquilo que o campo realmente pede. Reveja ambos manualmente.

## A quem afeta

- Pessoas com deficiências motoras, para quem escrever é lento ou cansativo e o preenchimento automático poupa um esforço real.
- Pessoas com deficiências cognitivas ou de memória, que podem ter dificuldade em lembrar-se de dados como um código postal ou em escrevê-los.
- Pessoas que usam ferramentas que acrescentam símbolos ou etiquetas simplificadas aos tipos de campo conhecidos.
- Utilizadores de dispositivos móveis, que beneficiam de ter de premir menos teclas.

## Como corrigir

1. Para cada campo que pede dados sobre o utilizador, escolha a palavra-chave que corresponde à sua finalidade: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code`, entre outras.
2. Corrija a ortografia e a ordem. As partes opcionais vêm primeiro: um nome de secção (`section-…`), depois `shipping` ou `billing`, depois `home`, `work` ou `mobile` nos campos de contacto, e por fim a palavra-chave do campo.
3. Assegure que a palavra-chave é adequada ao tipo de campo; `tel` pertence a um campo de texto ou de telefone, não a um campo numérico.
4. Use `autocomplete="off"` apenas quando houver um motivo real, como um código de utilização única; é válido, mas elimina a vantagem.
5. Não use `autocomplete` para guardar etiquetas próprias; use antes um atributo `data-`.

## Exemplos

```html incorrect
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Código postal</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Código postal</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
