---
title: Substituir os mapas de imagem do lado do servidor por ligações reais
criteria: 2.1.1
---

## O que significa

Uma imagem tem o atributo `ismap` dentro de uma ligação. Trata-se de um mapa de imagem do lado do servidor: quando alguém clica na imagem, o navegador envia as coordenadas do clique para o servidor, que decide então para onde ir.

Como o destino depende do sítio onde o ponteiro do rato cai, as regiões da imagem não podem ser alcançadas nem escolhidas com o teclado. As tecnologias de apoio também não conseguem listar as regiões, porque a página não diz quais são nem para onde levam.

## Quem é afetado

- Os utilizadores de teclado, que só conseguem seguir a ligação como um todo, sem escolher uma região.
- Os utilizadores de leitores de ecrã, que não sabem que as regiões existem.
- Os utilizadores de controlo por voz e de manípulos, que não conseguem apontar para uma posição exata.
- As pessoas com tremores ou controlo motor fino limitado, que têm dificuldade em acertar em pequenas áreas de clique.

## Como corrigir

1. Remova o atributo `ismap` e a ligação que depende dele.
2. Substitua-o por um mapa de imagem do lado do cliente: um elemento `<map>` com um `<area>` por região, cada um com um `href` e um `alt` que indique o destino. Associe-o à imagem com `usemap`.
3. Melhor ainda, ofereça as opções como uma lista normal de ligações ao lado da imagem, ou construa a imagem a partir de elementos com ligações separadas. Isto funciona em qualquer dispositivo.
4. Dê à própria imagem uma alternativa textual que descreva o que mostra.

A verificação encontra o atributo `ismap`. Não testa se as ligações que o substituem abrangem todos os destinos que o mapa antigo oferecia, por isso compare-os manualmente.

## Exemplos

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Regiões de vendas" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Regiões de vendas" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Região Norte">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Região Sul">
</map>
```
