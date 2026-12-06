---
title: Dar a cada ligação um texto que diga para onde leva
criteria: 2.4.4, 4.1.2
---

## O que significa

Uma ligação não tem nome acessível. Pode conter apenas uma imagem sem texto `alt`, um ícone de tipo de letra ou um SVG sem etiqueta, ou nada. Um leitor de ecrã anuncia então "ligação" e talvez o endereço, e o utilizador não tem forma de saber para onde leva.

As ligações são uma das principais formas de as pessoas se moverem num site. Os utilizadores de leitores de ecrã abrem muitas vezes uma lista de todas as ligações de uma página e escolhem uma, pelo que o nome de cada ligação tem de fazer sentido, idealmente mesmo fora de contexto.

A verificação consegue encontrar ligações sem qualquer nome. Não consegue avaliar se um nome como "Clique aqui" ou "Mais" é suficientemente claro; esses passam a verificação, mas devem ser revistos por uma pessoa, sobretudo quando várias ligações da página partilham o mesmo texto vago.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que não ouvem nada útil quando chegam à ligação.
- Os utilizadores de controlo por voz, que precisam de um nome para dizer e seguir a ligação.
- Os utilizadores de teclado com baixa visão, que podem ampliar o ecrã e ver apenas parte do contexto à volta de uma ligação.
- As pessoas com incapacidades cognitivas, que beneficiam de um texto de ligação que indique claramente o destino.

## Como corrigir

1. Coloque texto descritivo dentro do elemento `<a>`: "Descarregar o relatório anual de 2024" em vez de "Descarregar".
2. Numa ligação de imagem, dê ao `<img>` um `alt` que descreva o destino ou a ação.
3. Numa ligação de ícone, adicione texto visualmente oculto dentro da ligação, ou um `aria-label` no `<a>`, e oculte o próprio ícone com `aria-hidden="true"`.
4. Evite várias ligações com o mesmo texto que apontem para destinos diferentes. Torne cada uma específica, ou acrescente contexto que faça parte do nome.
5. Remova os elementos `<a>` vazios que sobraram de modelos ou de âncoras.
6. Certifique-se de que a ligação tem um `href`; um `<a>` sem ele não é de todo uma ligação.

## Exemplos

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="A sua conta"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Página inicial da Biblioteca Lakeside"></a>
```
