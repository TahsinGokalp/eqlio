---
title: Começar a página com uma ligação para saltar para o conteúdo que funcione
criteria: 2.4.1
---

## O que significa

Uma ligação para saltar para o conteúdo permite aos utilizadores de teclado passar à frente do cabeçalho e da navegação que se repetem em cada página e ir diretamente para o conteúdo principal. Normalmente é a primeira ligação da página, oculta até receber o foco.

Durante a análise, um navegador real percorre a página com a tecla Tab. A verificação reporta uma falha quando uma das três primeiras paragens de tabulação é uma ligação para um ponto da mesma página, mas o seu destino não existe ou segui-la não move o foco para lá. Reporta a página para revisão quando não há uma ligação deste tipo entre as primeiras paragens e há pelo menos cinco paragens antes do conteúdo principal, ou dez numa página sem um marco (landmark) `<main>`.

Uma página sem ligação para saltar para o conteúdo pode, mesmo assim, permitir ignorar os blocos repetidos com marcos e cabeçalhos, entre os quais os utilizadores de leitores de ecrã podem saltar. A verificação não consegue avaliar se isso é suficiente, pelo que uma pessoa decide nas páginas reportadas para revisão.

## Quem é afetado

- Os utilizadores de teclado, que de outro modo teriam de percorrer toda a navegação com a tecla Tab em cada página.
- As pessoas que utilizam manípulos ou outros métodos de entrada lentos, para quem cada passo adicional custa.
- Os utilizadores de ampliadores de ecrã, que podem não ver onde começa o conteúdo principal.

## Como corrigir

1. Faça de uma ligação "Saltar para o conteúdo principal" o primeiro elemento focável da página.
2. Aponte-a para o `id` do conteúdo principal, por exemplo `href="#main"` e `<main id="main">`.
3. Se seguir a ligação não mover o foco em todos os navegadores, adicione `tabindex="-1"` ao destino.
4. A ligação pode estar oculta até receber o foco, mas tem então de se tornar visível.
5. Siga a ligação com o teclado e verifique que o Tab seguinte vai para o primeiro elemento do conteúdo principal.

## Exemplos

```html incorrect
<a href="#content" class="skip-link">Saltar para o conteúdo principal</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Saltar para o conteúdo principal</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
