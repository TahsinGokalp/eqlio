---
title: Dar uma alternativa textual a cada área clicável de um mapa de imagem
criteria: 2.4.4, 4.1.2
---

## O que significa

Um mapa de imagem divide uma imagem em várias regiões clicáveis, cada uma definida por um elemento `<area>` com um `href`. Pelo menos uma dessas regiões não tem texto que a tecnologia de apoio possa usar como nome: não tem atributo `alt`, ou o `alt` está vazio, e não existe `aria-label` nem `aria-labelledby` que preencha essa falta.

Cada `<area>` comporta-se como uma ligação. Quando não tem nome, um leitor de ecrã pode ler o nome do ficheiro ou o URL, ou anunciar apenas "ligação", e o utilizador não consegue saber para onde leva. O `alt` do `<img>` principal não dá nome às regiões; cada uma precisa do seu.

A verificação consegue encontrar uma área sem qualquer nome. Não consegue dizer se o texto escrito corresponde de facto à região que descreve, por isso confira as alternativas com a imagem.

## A quem afeta

- Utilizadores de leitores de ecrã e de braille, que ouvem cada área como uma ligação e dependem do seu nome para escolher uma.
- Utilizadores de controlo por voz, que precisam de um nome visível ou falado para ativar a região certa.
- Pessoas que navegam com as imagens desativadas, que podem ver apenas o texto da ligação no lugar da imagem.

## Como corrigir

1. Encontre cada `<area>` com `href` dentro do `<map>`.
2. Dê a cada uma um `alt` que diga para onde a ligação leva ou o que faz, como o nome da região ou a página que abre.
3. Torne cada nome suficientemente distinto para separar as áreas quando são apresentadas numa lista, fora do contexto.
4. Mantenha também o `alt` do `<img>`; deve descrever a imagem no seu conjunto, por exemplo "Mapa das secções da loja".
5. Se as regiões forem formas simples, considere substituir o mapa de imagem por ligações normais sobrepostas à imagem, ou por uma simples lista de ligações ao lado. Costuma ser mais fácil de formatar e de fazer funcionar em ecrãs pequenos.
6. Uma `<area>` sem `href` não é uma ligação e esta regra não a verifica.

## Exemplos

```html incorrect
<img src="/images/floor-plan.png" alt="Planta da loja" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Planta da loja" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Secção de jardim">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Secção de cozinha">
</map>
```
