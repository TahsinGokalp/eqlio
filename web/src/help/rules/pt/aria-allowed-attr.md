---
title: Usar apenas atributos ARIA adequados à função do elemento
criteria: 4.1.2
---

## O que significa

Um elemento tem um atributo `aria-*` que a sua função não suporta. Cada função, quer venha do próprio elemento HTML quer de um atributo `role`, tem um conjunto de estados e propriedades que fazem sentido para ela. Um botão pode ser premido, uma caixa de verificação pode ser marcada, um separador pode ser selecionado, mas um botão não pode estar "marcado" e um cabeçalho não pode estar "expandido".

Quando um atributo não pertence à função, os navegadores e a tecnologia de apoio costumam ignorá-lo. O autor queria transmitir algo, como um estado ligado/desligado, mas o utilizador nunca o ouve. Em algumas combinações o resultado é pior: um leitor de ecrã pode anunciar uma mistura confusa de estados que não corresponde ao que está no ecrã.

A verificação compara cada atributo com a lista de atributos permitidos da função. Não consegue saber qual era a intenção, por isso é preciso decidir se o erro está no atributo ou na função.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem informação de estado ou ouvem estados sem sentido para o controlo.
- Utilizadores de linhas braille, que recebem a mesma informação em falta ou contraditória.
- Utilizadores de controlo por voz e de manípulos, cujas ferramentas dependem das funções e dos estados para descrever e operar os controlos.

## Como corrigir

1. Verifique que função tem o elemento. Sem atributo `role`, é a função própria do elemento, por exemplo `button` para `<button>`.
2. Decida o que pretende exprimir. Se um botão de alternância deve indicar "ligado" ou "desligado", o atributo suportado é `aria-pressed`, não `aria-checked`.
3. Substitua o atributo pelo que a função suporta, ou remova-o se não houver nada a transmitir.
4. Se o widget se comporta de facto como outro controlo, altere a função (ou, melhor ainda, o elemento) em conformidade, por exemplo uma verdadeira caixa de verificação em vez de um botão com estado marcado.
5. Atributos globais como `aria-label`, `aria-describedby` e `aria-hidden` são permitidos na maioria das funções; esta regra diz normalmente respeito a atributos de estado.
6. Teste o resultado com um leitor de ecrã para confirmar que o estado é anunciado e se atualiza quando muda.

## Exemplos

```html incorrect
<button type="button" aria-checked="true">Negrito</button>
<h2 aria-expanded="false">Dados de envio</h2>
```

```html correct
<button type="button" aria-pressed="true">Negrito</button>
<h2><button type="button" aria-expanded="false">Dados de envio</button></h2>
```
