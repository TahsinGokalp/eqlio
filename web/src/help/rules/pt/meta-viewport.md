---
title: Permitir a ampliação da página
criteria: 1.4.4
---

## O que significa

O elemento `<meta name="viewport">` da página impede a ampliação. Define `user-scalable=no` (ou `0`), ou define um `maximum-scale` tão baixo que a página não pode ser ampliada para o dobro do tamanho.

Nos telemóveis e tablets, a ampliação com dois dedos é muitas vezes a única forma de tornar legível um texto pequeno. Quando uma página a desativa, quem precisa de texto maior não tem forma de o obter. Alguns navegadores móveis já ignoram estas definições, mas muitas aplicações e navegadores incorporados continuam a respeitá-las, pelo que a página não deve contar com isso.

## Quem é afetado

- As pessoas com baixa visão que ampliam o texto para o ler.
- As pessoas mais velhas e qualquer pessoa que leia num ecrã pequeno com pouca luz.
- As pessoas com dificuldades de leitura ou incapacidades cognitivas, para quem um texto maior é mais fácil de seguir.
- As pessoas que ampliam o ecrã para ver pequenos detalhes em imagens, mapas ou gráficos.

## Como corrigir

1. Remova `user-scalable=no` ou `user-scalable=0` do atributo `content`.
2. Remova `maximum-scale`, ou defina-o com pelo menos `2` (um valor de `5` ou mais é melhor, para que seja possível ampliar muito além do dobro).
3. Mantenha `width=device-width, initial-scale=1`, que é o que a maioria das páginas responsivas precisa.
4. Verifique que o esquema da página continua a funcionar com ampliação: o texto deve reajustar-se e não ficar cortado nem sobreposto.
5. Se a ampliação foi desativada para evitar que o esquema saltasse, por exemplo quando um campo de formulário recebe o foco, corrija antes a causa, por exemplo dando aos campos de formulário um tamanho de letra de pelo menos 16px.

A verificação lê apenas as definições da área de visualização. Não consegue saber se a página continua a funcionar bem com uma ampliação de 200%, por isso teste-o.

## Exemplos

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
