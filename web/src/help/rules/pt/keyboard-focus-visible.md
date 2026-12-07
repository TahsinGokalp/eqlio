---
title: Mostrar onde está o foco do teclado
criteria: 2.4.7
---

## O que significa

Quando alguém prime a tecla Tab, o elemento que recebe o foco tem de mudar de forma visível, para que se veja onde se está na página. Durante a análise, um navegador real percorre a página com a tecla Tab. Em cada paragem, compara o elemento e a área à sua volta (8 píxeis de cada lado) com e sem foco.

A verificação reporta uma falha quando nada muda no ecrã, normalmente porque a página remove o contorno do navegador com `outline: none` e não põe nada no seu lugar. Reporta um elemento para revisão quando a mudança é muito pequena, ou quando o foco chega a um elemento que está fora do ecrã ou não tem tamanho, como as ligações de um menu fechado que apenas foi deslocado para fora da vista.

A verificação consegue saber que algo mudou, não se a mudança é fácil de notar. Uma linha fina e clara pode passar a verificação e continuar a ser difícil de ver. Observe os elementos reportados e percorra a página com a tecla Tab para ver por onde passa o foco.

## Quem é afetado

- Os utilizadores de teclado, que não conseguem saber que ligação ou botão estão prestes a ativar.
- As pessoas com baixa visão ou com dificuldades de atenção, que precisam de um indicador de foco claro e forte para não se perderem.
- As pessoas que utilizam manípulos ou controlo por voz juntamente com o teclado.

## Como corrigir

1. Dê a cada elemento focável um estilo de foco visível, por exemplo com `:focus-visible`.
2. Utilize um contorno com algum afastamento do elemento, numa cor com contraste suficiente tanto com o elemento como com o fundo.
3. Nunca defina `outline: none` ou `outline: 0` sem uma alternativa pelo menos tão fácil de ver.
4. Oculte as ligações dos menus e painéis fechados com `display: none`, `visibility: hidden` ou o atributo `inert`, para que o foco não chegue a algo que não se vê.
5. Percorra a página com a tecla Tab e verifique que se vê sempre onde está o foco.

## Exemplos

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Produtos</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Produtos</a>
  <a href="/contact">Contacto</a>
</nav>
```
