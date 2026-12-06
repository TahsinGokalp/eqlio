---
title: Manter o conteúdo oculto fora da ordem de foco do teclado
criteria: 4.1.2
---

## O que significa

Um elemento marcado com `aria-hidden="true"` pode ainda receber o foco do teclado, porque é ele próprio focável ou porque contém ligações, botões, campos de formulário ou elementos com um `tabindex` igual ou superior a zero. `aria-hidden` retira conteúdo daquilo que a tecnologia de apoio comunica, mas não impede o navegador de mover o foco para lá.

O resultado é uma paragem "fantasma" na ordem de tabulação. Um utilizador de leitor de ecrã prime Tab e chega a algo que é anunciado sem nome nem função, ou que nem sequer é anunciado. Não consegue saber o que tem o foco nem o que acontece se premir Enter.

Isto vem normalmente de menus fora do ecrã, de carrosséis que ocultam os diapositivos inativos, ou de conteúdo duplicado que foi ocultado dos leitores de ecrã sem ter sido também tornado não focável.

## A quem afeta

- Utilizadores de leitores de ecrã, que chegam a paragens de foco silenciosas ou sem sentido.
- Utilizadores de teclado com baixa visão, que podem perder a noção de onde está o foco quando este cai em conteúdo oculto ou fora do ecrã.
- Utilizadores de controlo por voz, que podem não conseguir indicar o elemento que tem o foco.

## Como corrigir

1. Decida se o conteúdo deve ficar oculto para todos. Se não for para estar visível neste momento, oculte-o completamente com o atributo `hidden` ou com `display: none`; nesse caso não precisa de `aria-hidden`.
2. Se o conteúdo continuar visível mas tiver de ser ignorado, torne tudo o que está dentro dele não focável: acrescente `tabindex="-1"` às ligações e aos controlos personalizados e `disabled` aos campos de formulário, ou use o atributo `inert` no contentor.
3. Se o conteúdo for para ser usado, remova antes `aria-hidden`.
4. Lembre-se de desfazer estas alterações quando o conteúdo voltar a ficar ativo, por exemplo quando um menu abre ou um diapositivo passa a ser o atual.
5. A verificação encontra conteúdo focável dentro de áreas ocultas; percorra a página com a tecla Tab para confirmar que o foco nunca desaparece.

## Exemplos

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Início</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Início</a>
  <a href="/contact">Contacto</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Diapositivo anterior</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Diapositivo anterior</button>
</div>
```
