---
title: Permitir que o conteúdo caiba num ecrã estreito sem deslocamento horizontal
criteria: 1.4.10
---

## O que significa

Quem amplia um navegador de computador para 400 % vê a página numa área de visualização com apenas 320 píxeis CSS de largura, a largura de um telemóvel pequeno. O conteúdo tem então de se reajustar numa só coluna, que se desloca apenas para cima e para baixo. Se for preciso deslocar a página na horizontal para ler cada linha, ou se parte do conteúdo ficar cortada na margem, a página torna-se difícil ou impossível de utilizar.

Durante a análise, um navegador real estreita a página para 320 píxeis CSS. A verificação reporta uma falha por cada elemento que ultrapassa a lateral do ecrã, indicando o mais exterior. Tabelas de dados, código, mapas, vídeo, frames e outros conteúdos que precisam de duas dimensões podem deslocar-se na horizontal, como o critério de sucesso permite, e não são reportados. Também reporta o texto que uma caixa com o excesso oculto passa a cortar nessa largura.

Alguns resultados ficam para revisão: uma imagem ou um desenho mais largo do que o ecrã, uma parte da página que se desloca na horizontal numa caixa própria, uma caixa que corta conteúdo lateral, como um carrossel, texto encurtado com reticências e texto que passa a sobrepor-se a outro texto. Podem ser intencionais ou precisar de duas dimensões; uma pessoa decide. A verificação olha para a página tal como é carregada; menus, caixas de diálogo e outros estados têm de ser verificados manualmente.

## Quem é afetado

- As pessoas com baixa visão que ampliam a página para a ler.
- As pessoas que utilizam um telemóvel ou uma janela de navegador estreita.
- As pessoas com dificuldades de leitura ou de atenção, que se perdem quando têm de deslocar a página para um lado e para o outro em cada linha.

## Como corrigir

1. Utilize esquemas flexíveis (flexbox, grid) e larguras relativas em vez de larguras fixas em píxeis.
2. Permita que as imagens e os conteúdos multimédia encolham com `max-width: 100%` e `height: auto`.
3. Utilize media queries para empilhar colunas, barras de ferramentas e navegação em larguras estreitas.
4. Permita que palavras e endereços longos sejam quebrados com `overflow-wrap: anywhere`.
5. Coloque as tabelas de dados largas e o código num contentor que se desloca na horizontal por si só, para que o resto da página não o faça.
6. Amplie a página para 400 % num navegador de computador com 1280 píxeis de largura e verifique que nada precisa de deslocamento horizontal.

## Exemplos

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
