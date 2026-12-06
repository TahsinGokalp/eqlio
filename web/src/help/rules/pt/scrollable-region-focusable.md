---
title: Tornar as áreas deslocáveis acessíveis pelo teclado
criteria: 2.1.1, 2.1.3
---

## O que significa

Um elemento da página tem a sua própria barra de deslocamento, porque o seu conteúdo é maior do que a caixa e o seu `overflow` está definido como `auto` ou `scroll`. Mas nem o elemento nem nada no seu interior pode receber o foco do teclado.

Os utilizadores de rato e de ecrã tátil conseguem deslocar a área, mas os utilizadores de teclado não conseguem mover o foco para dentro dela, pelo que as teclas de seta e Page Down deslocam a página inteira. O conteúdo cortado nunca pode ser lido. Alguns navegadores já tornam estas áreas focáveis por si próprios, mas nem todos o fazem, pelo que a página não deve contar com isso.

## Quem é afetado

- Os utilizadores de teclado, que não conseguem deslocar a área para ver o conteúdo oculto.
- As pessoas com incapacidades motoras que utilizam manípulos ou outros meios de entrada semelhantes a um teclado.
- Os utilizadores de leitores de ecrã, que podem não saber que a área se desloca nem o que contém.

## Como corrigir

1. Adicione `tabindex="0"` ao elemento deslocável para que os utilizadores de teclado lhe possam dar o foco e deslocá-lo com as teclas de seta.
2. Dê-lhe um nome e uma função para que os leitores de ecrã anunciem o que é, por exemplo `role="region"` com `aria-label` ou com `aria-labelledby` a apontar para o seu cabeçalho.
3. Certifique-se de que o contorno de foco é claramente visível no elemento.
4. Se a área contiver ligações ou campos de formulário, verifique que dar-lhes o foco também desloca a parte oculta para a vista; se todo o conteúdo puder ser alcançado dessa forma, não é necessária uma paragem de tabulação adicional.
5. Pergunte-se se o deslocamento interior é de todo necessário. Deixar o conteúdo crescer com a página é muitas vezes mais simples para todos.

A verificação encontra áreas deslocáveis sem um elemento focável. Não consegue saber se todas as partes do conteúdo podem ser alcançadas, por isso teste com o teclado.

## Exemplos

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Termos e condições …</p>
  <p>Mais texto que não cabe …</p>
</div>
```

```html correct
<h2 id="terms-heading">Termos e condições</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Termos e condições …</p>
  <p>Mais texto que não cabe …</p>
</div>
```
